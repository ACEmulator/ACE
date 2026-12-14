using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Server.Physics;
using ACE.Server.Physics.Common;

namespace ACE.Server.Tests.Physics
{
    /// <summary>
    /// PhysicsObj.CollisionTable: track_object_collision notes an object that is touched, report_collision_end takes it out again
    /// </summary>
    [TestClass]
    public class CollisionTableTests
    {
        private static PhysicsObj Make(uint id) => new PhysicsObj { ID = id, WeenieObj = WeenieObject.DummyObject };

        [TestMethod]
        public void TrackObjectCollision_TouchedAgain_KeepsOneRecordWithTheNewTimeAndState()
        {
            var obj = Make(0x80000001);
            var other = Make(0x80000002);

            obj.track_object_collision(other, false);

            Assert.AreEqual(1, obj.CollisionTable.Count);
            Assert.AreEqual(PhysicsTimer.CurrentTime, obj.CollisionTable[other.ID].TouchedTime);
            Assert.IsFalse(obj.CollisionTable[other.ID].Ethereal);

            // touched two seconds ago, and ethereal since
            obj.CollisionTable[other.ID].TouchedTime -= 2.0;
            other.State |= PhysicsState.Ethereal;

            obj.track_object_collision(other, false);

            Assert.AreEqual(1, obj.CollisionTable.Count);
            Assert.AreEqual(PhysicsTimer.CurrentTime, obj.CollisionTable[other.ID].TouchedTime);
            Assert.IsTrue(obj.CollisionTable[other.ID].Ethereal);

            // and no longer ethereal
            other.State &= ~PhysicsState.Ethereal;

            obj.track_object_collision(other, false);

            Assert.IsFalse(obj.CollisionTable[other.ID].Ethereal);

            // it was touched again, so the collision has not ended
            obj.report_collision_end(false);

            Assert.IsTrue(obj.CollisionTable.ContainsKey(other.ID));
        }

        [TestMethod]
        public void ReportCollisionEnd_EndsTheCollisionsNotTouchedForASecond()
        {
            var obj = Make(0x80000001);
            var first = Make(0x80000002);
            var second = Make(0x80000003);
            var third = Make(0x80000004);

            obj.track_object_collision(first, false);
            obj.track_object_collision(second, false);
            obj.track_object_collision(third, false);

            // nothing has ended
            obj.report_collision_end(false);

            Assert.AreEqual(3, obj.CollisionTable.Count);

            obj.CollisionTable[first.ID].TouchedTime -= 2.0;
            obj.CollisionTable[third.ID].TouchedTime -= 2.0;

            obj.report_collision_end(false);

            Assert.AreEqual(1, obj.CollisionTable.Count);
            Assert.IsTrue(obj.CollisionTable.ContainsKey(second.ID));

            // half a second is not enough
            obj.CollisionTable[second.ID].TouchedTime -= 0.5;

            obj.report_collision_end(false);

            Assert.AreEqual(1, obj.CollisionTable.Count);
        }

        [TestMethod]
        public void ReportCollisionEnd_EtherealObject_EndsAsSoonAsTimeHasPassed()
        {
            var obj = Make(0x80000001);
            var solid = Make(0x80000002);
            var ethereal = Make(0x80000003);
            ethereal.State |= PhysicsState.Ethereal;

            obj.track_object_collision(solid, false);
            obj.track_object_collision(ethereal, false);

            obj.report_collision_end(false);

            Assert.AreEqual(2, obj.CollisionTable.Count);

            obj.CollisionTable[solid.ID].TouchedTime -= 0.5;
            obj.CollisionTable[ethereal.ID].TouchedTime -= 0.5;

            obj.report_collision_end(false);

            Assert.AreEqual(1, obj.CollisionTable.Count);
            Assert.IsTrue(obj.CollisionTable.ContainsKey(solid.ID));
        }

        [TestMethod]
        public void ReportCollisionEnd_Forced_EndsEveryCollision()
        {
            var obj = Make(0x80000001);

            obj.track_object_collision(Make(0x80000002), false);
            obj.track_object_collision(Make(0x80000003), false);

            obj.report_collision_end(true);

            Assert.AreEqual(0, obj.CollisionTable.Count);

            // an empty table
            obj.report_collision_end(true);
            obj.report_collision_end(false);

            Assert.AreEqual(0, obj.CollisionTable.Count);
        }
    }
}
