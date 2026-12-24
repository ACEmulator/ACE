using System.Numerics;

using Timers = ACE.Server.Entity.Timers;
using ACE.Server.Physics;
using ACE.Server.Physics.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    [DoNotParallelize]
    public class ObjectMaintTests
    {
        private readonly ObjCell cell = new ObjCell(0x01010001);
        private readonly PhysicsObj observer = new PhysicsObj { ID = 0x50000001 };
        private readonly PhysicsObj subject = new PhysicsObj { ID = 0x80000001 };
        private readonly double start = PhysicsTimer.CurrentTime;

        private static void SetTime(double time)
        {
            // Drive the actual heartbeat clock without sleeping or exposing a public setter.
            typeof(Timers).GetProperty(nameof(Timers.PortalYearTicks)).SetValue(null, time);
        }

        [TestInitialize]
        public void Initialize()
        {
            observer.CurCell = subject.CurCell = cell;
            Assert.IsTrue(observer.handle_visible_obj(subject));
            subject.CurCell = new ObjCell(0x05050001);
            Assert.IsFalse(observer.handle_visible_obj(subject));
            Assert.AreEqual(1, observer.ObjMaint.GetDestructionQueueCount());
            subject.CurCell = cell;
        }

        [TestCleanup]
        public void Cleanup() => SetTime(start);

        [TestMethod]
        [DataRow(24.99, false)]
        [DataRow(25.0, true)]
        [DataRow(25.01, true)]
        public void ReturnBeforeHeartbeat(double elapsed, bool expectCreate)
        {
            SetTime(start + elapsed);
            var create = observer.handle_visible_obj(subject);
            var removed = observer.ObjMaint.DestroyObjects();

            Assert.AreEqual(0, removed.Count, $"Cleanup removed a visible object, create={create}");
            Assert.AreEqual(expectCreate, create);
            Assert.AreEqual(0, observer.ObjMaint.GetDestructionQueueCount());
            Assert.IsTrue(observer.ObjMaint.VisibleObjectsContainsKey(subject.ID));
            Assert.AreSame(subject, observer.ObjMaint.GetKnownObject(subject.ID));
            Assert.AreEqual(1, subject.ObjMaint.GetKnownPlayersCount());
        }

        [TestMethod]
        [DataRow(24.99, VisibilityTransition.Resumed)]
        [DataRow(25.0, VisibilityTransition.NewlyKnown)]
        [DataRow(25.01, VisibilityTransition.NewlyKnown)]
        public void ObserverReturnsToCell(double elapsed, VisibilityTransition expected)
        {
            var room = new EnvCell { ID = 0x01010100 };
            var other = new EnvCell { ID = 0x01010101 };
            observer.CurLandblock = new Landblock();
            observer.CurCell = subject.CurCell = room;
            room.AddObject(subject);
            var newcomer = new PhysicsObj { ID = 0x50000002, CurCell = room };
            room.AddObject(newcomer);

            SetTime(start + elapsed);
            var create = observer.handle_visible_cells(out var resumed);
            Assert.IsTrue(create.Contains(newcomer));
            Assert.AreEqual(expected == VisibilityTransition.NewlyKnown, create.Contains(subject));
            Assert.AreEqual(expected == VisibilityTransition.Resumed ? 1 : 0, resumed.Count);
            if (resumed.Count > 0)
                Assert.AreSame(subject, resumed[0]);
            Assert.AreEqual(VisibilityTransition.None, observer.UpdateObjectVisibility(subject));
            Assert.AreEqual(0, observer.ObjMaint.GetDestructionQueueCount());

            observer.CurCell = other;
            observer.handle_visible_cells();
            Assert.AreEqual(2, observer.ObjMaint.GetDestructionQueueCount());
            observer.CurCell = room;
            Assert.AreEqual(0, observer.handle_visible_cells(out resumed).Count);
            Assert.AreEqual(2, resumed.Count);
        }

        [TestMethod]
        public void MovingSubjectResumesOnlyOnce()
        {
            Assert.AreEqual(VisibilityTransition.Resumed, observer.UpdateObjectVisibility(subject));
            Assert.AreEqual(VisibilityTransition.None, observer.UpdateObjectVisibility(subject));
            Assert.AreEqual(0, observer.ObjMaint.AddVisibleObjects(new[] { subject }, out var resumed).Count);
            Assert.AreEqual(0, resumed.Count);
            SetTime(start + 30);
            Assert.AreEqual(0, observer.ObjMaint.DestroyObjects().Count);
        }

        [TestMethod]
        public void RepeatedOcclusionDoesNotExtendDeadline()
        {
            SetTime(start + 10);
            subject.CurCell = new ObjCell(0x05050001);
            Assert.AreEqual(VisibilityTransition.None, observer.UpdateObjectVisibility(subject));
            SetTime(start + 25);
            Assert.AreEqual(1, observer.ObjMaint.DestroyObjects().Count);
            subject.CurCell = cell;
            Assert.AreEqual(VisibilityTransition.NewlyKnown, observer.UpdateObjectVisibility(subject));
        }

        [TestMethod]
        public void ExpiredSubjectMustPassInitialClampAgain()
        {
            subject.Position.Frame.Origin = new Vector3(150, 0, 0);
            SetTime(start + 25);
            Assert.AreEqual(VisibilityTransition.None, observer.UpdateObjectVisibility(subject));
            Assert.AreEqual(0, observer.ObjMaint.GetDestructionQueueCount());
            Assert.AreEqual(0, subject.ObjMaint.GetKnownPlayersCount());
            Assert.IsFalse(observer.ObjMaint.KnownObjectsContainsKey(subject.ID));
            subject.Position.Frame.Origin = Vector3.Zero;
            Assert.AreEqual(VisibilityTransition.NewlyKnown, observer.UpdateObjectVisibility(subject));
        }

        [TestMethod]
        [DataRow(24.99, VisibilityTransition.Resumed)]
        [DataRow(25.0, VisibilityTransition.NewlyKnown)]
        public void ReturningPlayerDoesNotDisruptOtherObservers(double elapsed, VisibilityTransition expected)
        {
            var witness = new PhysicsObj { ID = 0x50000002, CurCell = cell };
            var player = new PhysicsObj { ID = 0x50000003, CurCell = cell };
            Assert.IsTrue(observer.handle_visible_obj(player));
            Assert.IsTrue(witness.handle_visible_obj(player));
            observer.ObjMaint.AddObjectToBeDestroyed(player);

            SetTime(start + elapsed);
            Assert.AreEqual(expected, observer.UpdateObjectVisibility(player));
            observer.ObjMaint.DestroyObjects();
            Assert.AreEqual(VisibilityTransition.None, witness.UpdateObjectVisibility(player));
            Assert.AreEqual(2, player.ObjMaint.GetKnownPlayersCount());
            Assert.AreEqual(1, observer.ObjMaint.GetKnownPlayersCount());
            Assert.AreSame(player, observer.ObjMaint.GetKnownObject(player.ID));
            Assert.IsTrue(observer.ObjMaint.VisibleObjectsContainsKey(player.ID));
            Assert.IsTrue(witness.ObjMaint.VisibleObjectsContainsKey(player.ID));
        }

        [TestMethod]
        public void ReplacementDoesNotInheritRetention()
        {
            var replacement = new PhysicsObj { ID = subject.ID, CurCell = cell };
            Assert.AreEqual(VisibilityTransition.NewlyKnown, observer.UpdateObjectVisibility(replacement));
            Assert.AreSame(replacement, observer.ObjMaint.GetKnownObject(subject.ID));
            Assert.AreEqual(0, subject.ObjMaint.GetKnownPlayersCount());
            Assert.AreEqual(1, replacement.ObjMaint.GetKnownPlayersCount());
            SetTime(start + 30);
            Assert.AreEqual(0, observer.ObjMaint.DestroyObjects().Count);
        }
    }
}
