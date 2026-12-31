using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using ACE.Physics.Common;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics.Library
{
    [TestClass]
    public class VisibilityReadmissionTests
    {
        private static (PhysicsWorld, ObjCell) Room()
        {
            var world = new PhysicsWorld(DatFiles.Require()) { CurrentTime = 0, InitialClampDist = 96 };
            var block = Worlds.Samples().First(b => b.Buildings == 0 && b.Cells > 10);
            var room = world.GetLandCell((block.Id & 0xffff0000u) | 0x100u);
            return (world, room);
        }

        private static PhysicsObj Make(PhysicsWorld world, ObjCell room, uint id) =>
            new PhysicsObj(world) { Id = id, CurCell = room, CurLandblock = room.CurLandblock };

        [TestMethod]
        [DataRow(24.99, false)]
        [DataRow(25.0, false)]
        [DataRow(25.01, false)]
        [DataRow(24.99, true)]
        [DataRow(25.0, true)]
        [DataRow(25.01, true)]
        public void ReturnsRespectTheDeadlineBeforeCleanup(double elapsed, bool scan)
        {
            var (world, room) = Room();
            var observer = Make(world, room, 0x50000001);
            var subject = Make(world, room, 0x80000002);
            room.AddObject(subject);
            var witness = Make(world, room, 0x50000003);
            Assert.IsTrue(observer.HandleVisibleObj(subject));
            Assert.IsTrue(witness.HandleVisibleObj(subject));
            var tracking = observer.ObjMaint;
            tracking.AddObjectToBeDestroyed(subject);
            // A second observation while hidden must not extend the original deadline.
            world.CurrentTime = 10;
            tracking.AddObjectToBeDestroyed(subject);
            world.CurrentTime = elapsed;
            var created = new List<PhysicsObj>();
            if (scan)
                observer.HandleVisibleCells(created);
            bool create = scan ? created.Contains(subject) : observer.HandleVisibleObj(subject);
            var queued = tracking.GetDestructionQueueCount();
            var removed = tracking.DestroyObjects();
            bool visible = tracking.VisibleObjectsContainsKey(subject.Id);
            Assert.IsTrue(witness.ObjMaint.VisibleObjectsContainsKey(subject.Id));
            Assert.AreEqual(0, queued);
            Assert.AreEqual(elapsed >= 25, create);
            Assert.AreEqual(0, removed);
            Assert.IsTrue(visible);
            Assert.AreSame(subject, tracking.GetKnownObject(subject.Id));
            Assert.AreEqual(2, subject.ObjMaint.GetKnownPlayersCount());
            Assert.IsFalse(observer.HandleVisibleObj(subject));
        }

        [TestMethod]
        public void ExpiredObjectMustPassInitialClampAgain()
        {
            var (world, room) = Room();
            var observer = Make(world, room, 0x50000001);
            var subject = Make(world, room, 0x80000002);
            Assert.IsTrue(observer.HandleVisibleObj(subject));
            observer.ObjMaint.AddObjectToBeDestroyed(subject);
            world.CurrentTime = 25;
            subject.Position.Frame.Origin = new Vector3(105, 0, 0);
            bool sent = observer.HandleVisibleObj(subject);
            var tracking = observer.ObjMaint;
            Assert.IsFalse(sent);
            Assert.IsFalse(tracking.VisibleObjectsContainsKey(subject.Id));
            Assert.IsFalse(tracking.KnownObjectsContainsKey(subject.Id));
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void SameIdReplacementDoesNotInheritVisibility(bool hidden)
        {
            var (world, room) = Room();
            var observer = Make(world, room, 0x50000001);
            var subject = Make(world, room, 0x80000002);
            observer.HandleVisibleObj(subject);
            if (hidden)
                observer.ObjMaint.AddObjectToBeDestroyed(subject);
            var other = Make(world, room, subject.Id);
            bool sent = observer.HandleVisibleObj(other);
            world.CurrentTime = 26;
            observer.ObjMaint.DestroyObjects();
            Assert.IsTrue(sent);
            Assert.AreSame(other, observer.ObjMaint.GetKnownObject(subject.Id));
            Assert.AreEqual(0, subject.ObjMaint.GetKnownPlayersCount());
            Assert.AreEqual(1, other.ObjMaint.GetKnownPlayersCount());
        }

        [TestMethod]
        [DataRow(24.99)]
        [DataRow(25.0)]
        [DataRow(25.01)]
        public void ReturningPlayerKeepsBothObservers(double elapsed)
        {
            var (world, room) = Room();
            var first = Make(world, room, 0x50000001);
            var second = Make(world, room, 0x50000002);
            var target = Make(world, room, 0x50000003);
            first.HandleVisibleObj(target);
            second.HandleVisibleObj(target);
            first.ObjMaint.AddObjectToBeDestroyed(target);
            world.CurrentTime = elapsed;
            bool create = first.HandleVisibleObj(target);
            first.ObjMaint.DestroyObjects();
            Assert.AreEqual(elapsed >= 25, create);
            Assert.AreEqual(2, target.ObjMaint.GetKnownPlayersCount());
            Assert.AreEqual(1, first.ObjMaint.GetKnownPlayersCount());
            Assert.IsTrue(second.ObjMaint.VisibleObjectsContainsKey(target.Id));
        }

        [TestMethod]
        public void CleanupDoesNotEraseReadmittedSubjects()
        {
            var (world, room) = Room();
            var observer = Make(world, room, 0x50000001);
            for (int i = 0; i < 128; i++)
            {
                var actor = Make(world, room, 0x80000001 + (uint)i * 64);
                Assert.IsTrue(observer.HandleVisibleObj(actor));
                observer.ObjMaint.AddObjectToBeDestroyed(actor);
            }
            world.CurrentTime = 25;
            var all = new List<PhysicsObj>();
            observer.ObjMaint.GetKnownObjectsValues(all);
            var fresh = all.Count(actor => observer.HandleVisibleObj(actor));
            int swept = observer.ObjMaint.DestroyObjects();
            Assert.AreEqual(0, swept, $"Fresh admissions before cleanup = {fresh}");
            Assert.AreEqual(128, fresh);
            Assert.AreEqual(128, observer.ObjMaint.GetVisibleObjectsCount());
        }
    }
}
