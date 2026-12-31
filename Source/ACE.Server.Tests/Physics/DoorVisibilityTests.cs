using ACE.Server.Physics;
using ACE.Server.Physics.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class DoorVisibilityTests
    {
        private readonly PhysicsObj door = new PhysicsObj { ID = 0x7594D026 };
        private readonly PhysicsObj observer = new PhysicsObj { ID = 0x50000001 };
        private readonly PhysicsObj witness = new PhysicsObj { ID = 0x50000002 };

        private ObjectMaint Tracking => observer.ObjMaint;

        [TestInitialize]
        public void HideDoorFromOneObserver()
        {
            Assert.AreEqual(VisibilityTransition.NewlyKnown, Tracking.TrackVisibleObject(door));
            Assert.AreEqual(VisibilityTransition.NewlyKnown, witness.ObjMaint.TrackVisibleObject(door));
            Tracking.AddObjectToBeDestroyed(door);
        }

        [TestMethod]
        public void WarmRouteInvalidatesOnHideAndDrainsBeforeResume()
        {
            var tracking = witness.ObjMaint;
            Assert.AreEqual(DoorUpdate.Motion, tracking.RouteDoorUpdate(door, DoorUpdate.Motion));
            Assert.AreEqual(DoorUpdate.Physics, tracking.RouteDoorUpdate(door, DoorUpdate.Physics));
            tracking.AddObjectToBeDestroyed(door);
            Assert.AreEqual(DoorUpdate.None, tracking.RouteDoorUpdate(door, DoorUpdate.Physics));
            Assert.AreEqual(VisibilityTransition.Resumed, tracking.TrackVisibleObject(door));
            Assert.AreEqual(DoorUpdate.Motion | DoorUpdate.Physics, tracking.RouteDoorUpdate(door, DoorUpdate.Motion));
            Assert.AreEqual(DoorUpdate.None, tracking.RouteDoorUpdate(door, DoorUpdate.None));
        }

        [TestMethod]
        public void WarmRouteRequiresKnownInstanceEvenOnSlotCollision()
        {
            var tracking = witness.ObjMaint;
            var other = new PhysicsObj { ID = door.ID + 64 };
            Assert.AreEqual(DoorUpdate.Motion, tracking.RouteDoorUpdate(door, DoorUpdate.Motion));
            Assert.AreEqual(DoorUpdate.None, tracking.RouteDoorUpdate(other, DoorUpdate.Motion));
            Assert.AreEqual(DoorUpdate.None, tracking.RouteDoorUpdate(new PhysicsObj { ID = door.ID }, DoorUpdate.Motion));
            tracking.RemoveKnownObject(door);
            Assert.AreEqual(DoorUpdate.None, tracking.RouteDoorUpdate(door, DoorUpdate.Motion));
        }

        [TestMethod]
        public void CoalesceOnlyForTheAbsentObserver()
        {
            foreach (var update in new[] { DoorUpdate.Motion, DoorUpdate.Physics, DoorUpdate.Motion, DoorUpdate.Physics })
            {
                Assert.AreEqual(update, witness.ObjMaint.RouteDoorUpdate(door, update));
                Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(door, update));
            }

            Assert.AreEqual(VisibilityTransition.Resumed, Tracking.TrackVisibleObject(door));
            Assert.AreEqual(DoorUpdate.Motion | DoorUpdate.Physics, Tracking.RouteDoorUpdate(door, DoorUpdate.None));
            Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(door, DoorUpdate.None));
            Assert.AreEqual(DoorUpdate.None, witness.ObjMaint.RouteDoorUpdate(door, DoorUpdate.None));
        }

        [TestMethod]
        [DataRow(DoorUpdate.None)]
        [DataRow(DoorUpdate.Motion)]
        [DataRow(DoorUpdate.Physics)]
        public void OnlyMissedChannelsResume(DoorUpdate missed)
        {
            Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(door, missed));
            Tracking.AddVisibleObjects(new[] { door }, out var resumed);
            Assert.AreSame(door, resumed[0]);
            Assert.AreEqual(missed, Tracking.RouteDoorUpdate(door, DoorUpdate.None));
        }

        [TestMethod]
        public void BroadcastBetweenReadmissionAndCallbackDrainsPendingUpdates()
        {
            Tracking.RouteDoorUpdate(door, DoorUpdate.Motion);
            Tracking.RouteDoorUpdate(door, DoorUpdate.Physics);
            Tracking.TrackVisibleObject(door);
            Assert.AreEqual(DoorUpdate.Motion | DoorUpdate.Physics, Tracking.RouteDoorUpdate(door, DoorUpdate.Motion));
            Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(door, DoorUpdate.None));
        }

        [TestMethod]
        public void ForgottenDoorDoesNotResumeOnAnotherVisit()
        {
            Tracking.RouteDoorUpdate(door, DoorUpdate.Motion);
            Tracking.RemoveObject(door);
            Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(door, DoorUpdate.Physics));
            Assert.AreEqual(VisibilityTransition.NewlyKnown, Tracking.TrackVisibleObject(door));
            Tracking.AddObjectToBeDestroyed(door);
            Tracking.TrackVisibleObject(door);
            Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(door, DoorUpdate.None));
        }

        [TestMethod]
        public void ReplacementCannotInheritMissedMotion()
        {
            Tracking.RouteDoorUpdate(door, DoorUpdate.Motion);
            var replacement = new PhysicsObj { ID = door.ID };
            Assert.AreEqual(VisibilityTransition.NewlyKnown, Tracking.TrackVisibleObject(replacement));
            Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(door, DoorUpdate.Physics));
            Assert.AreEqual(DoorUpdate.None, Tracking.RouteDoorUpdate(replacement, DoorUpdate.None));
        }
    }
}
