using System.Numerics;

using Timers = ACE.Server.Entity.Timers;
using ACE.Server.Physics;
using ACE.Server.Physics.Common;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    [DoNotParallelize]
    public class LegacyVisibilityReadmissionTests
    {
        private readonly double start = PhysicsTimer.CurrentTime;
        private readonly ObjCell room = new ObjCell(0x01010001);
        private readonly PhysicsObj observer = new PhysicsObj { ID = 0x50000001 };
        private readonly PhysicsObj subject = new PhysicsObj { ID = 0x50000002 };

        // The legacy server shares one clock across all tests.
        private static void SetTime(double time) =>
            typeof(Timers).GetProperty(nameof(Timers.PortalYearTicks)).SetValue(null, time);

        [TestCleanup]
        public void RestoreTime() => SetTime(start);

        [TestInitialize]
        public void LeaveView()
        {
            observer.CurCell = subject.CurCell = room;
            Assert.IsTrue(observer.handle_visible_obj(subject));
            subject.CurCell = new ObjCell(0x05050001);
            Assert.IsFalse(observer.handle_visible_obj(subject));
            Assert.AreEqual(1, observer.ObjMaint.GetDestructionQueueCount());
            subject.CurCell = room;
        }

        [TestMethod]
        [DataRow(24.99, false)]
        [DataRow(25.00, true)]
        [DataRow(25.01, true)]
        public void ReturnBeforeNextSweep(double elapsed, bool expectCreate)
        {
            SetTime(start + elapsed);
            var create = observer.handle_visible_obj(subject);
            var removed = observer.ObjMaint.DestroyObjects();

            Assert.AreEqual(0, removed.Count);
            Assert.AreEqual(expectCreate, create);
            Assert.IsFalse(observer.handle_visible_obj(subject));
            Assert.AreSame(subject, observer.ObjMaint.GetKnownObject(subject.ID));
            Assert.IsTrue(observer.ObjMaint.VisibleObjectsContainsKey(subject.ID));
            Assert.AreEqual(1, subject.ObjMaint.GetKnownPlayersCount());
            Assert.AreEqual(1, observer.ObjMaint.GetKnownPlayersCount());
        }

        [TestMethod]
        public void ExpiredSubjectOutsideInitialRangeIsForgotten()
        {
            subject.Position.Frame.Origin = new Vector3(ObjectMaint.InitialClamp_Dist + 10, 0, 0);
            SetTime(start + ObjectMaint.DestructionTime);
            Assert.IsFalse(observer.handle_visible_obj(subject));
            Assert.AreEqual(0, observer.ObjMaint.GetDestructionQueueCount());
            Assert.IsFalse(observer.ObjMaint.VisibleObjectsContainsKey(subject.ID));
            Assert.IsFalse(observer.ObjMaint.KnownObjectsContainsKey(subject.ID));
            Assert.AreEqual(0, subject.ObjMaint.GetKnownPlayersCount());
        }
    }
}
