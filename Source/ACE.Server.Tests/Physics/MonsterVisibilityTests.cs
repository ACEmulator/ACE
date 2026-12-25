using ACE.Server.Physics;
using ACE.Server.Physics.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class MonsterVisibilityTests
    {
        private readonly PhysicsObj monster = new PhysicsObj { ID = 0x91f00a65 };
        private readonly PhysicsObj observer = new PhysicsObj { ID = 0x50000001 };
        private readonly PhysicsObj witness = new PhysicsObj { ID = 0x50000002 };

        [TestInitialize]
        public void Setup()
        {
            observer.ObjMaint.TrackVisibleObject(monster);
            witness.ObjMaint.TrackVisibleObject(monster);
            observer.ObjMaint.AddObjectToBeDestroyed(monster);
        }

        [TestMethod]
        [DataRow(VisibilityUpdate.Position)]
        [DataRow(VisibilityUpdate.Motion)]
        public void OnlyTheHiddenObserverDefers(VisibilityUpdate channel)
        {
            var live = witness.ObjMaint.RouteVisibilityUpdate(monster, channel, out var deferred, out var missed);
            Assert.AreEqual(channel, live);
            Assert.IsFalse(deferred);
            Assert.AreEqual(VisibilityUpdate.None, missed);

            var hidden = observer.ObjMaint.RouteVisibilityUpdate(monster, channel, out deferred, out missed);
            Assert.AreEqual(VisibilityUpdate.None, hidden);
            Assert.IsTrue(deferred);
            Assert.AreEqual(VisibilityUpdate.None, missed);
            Assert.AreEqual(VisibilityTransition.Resumed, observer.ObjMaint.TrackVisibleObject(monster));
            Assert.AreEqual(channel, observer.ObjMaint.RouteVisibilityUpdate(monster, VisibilityUpdate.None, out _, out _));
            Assert.AreEqual(VisibilityUpdate.None, observer.ObjMaint.RouteVisibilityUpdate(monster, VisibilityUpdate.None, out _, out _));
        }

        [TestMethod]
        [DataRow(VisibilityUpdate.None)]
        [DataRow(VisibilityUpdate.Position)]
        [DataRow(VisibilityUpdate.Motion)]
        public void FirstDeliveryDrainsBothChannels(VisibilityUpdate incoming)
        {
            var tracking = observer.ObjMaint;
            tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.Motion, out _, out _);
            for (var i = 0; i < 10; i++)
                tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.Position, out _, out _);

            tracking.AddVisibleObjects(new[] { monster }, out var resumed);
            Assert.AreSame(monster, resumed[0]);
            var send = tracking.RouteVisibilityUpdate(monster, incoming, out var deferred, out var missed);
            Assert.AreEqual(VisibilityUpdate.Motion | VisibilityUpdate.Position, send);
            Assert.AreEqual(send, missed);
            Assert.IsFalse(deferred);
            Assert.AreEqual(VisibilityUpdate.None, tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.None, out _, out _));
        }

        [TestMethod]
        public void UnknownOrReplacedInstanceCannotConsumePendingMovement()
        {
            var tracking = observer.ObjMaint;
            tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.Motion, out _, out _);
            var replacement = new PhysicsObj { ID = monster.ID };
            Assert.AreEqual(VisibilityTransition.NewlyKnown, tracking.TrackVisibleObject(replacement));
            Assert.AreEqual(VisibilityUpdate.None, tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.Position, out var deferred, out _));
            Assert.IsFalse(deferred);
            Assert.AreEqual(VisibilityUpdate.None, tracking.RouteVisibilityUpdate(replacement, VisibilityUpdate.None, out _, out _));
        }

        [TestMethod]
        public void SecondOcclusionPreservesUndeliveredUpdate()
        {
            var tracking = observer.ObjMaint;
            tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.Position, out _, out _);
            tracking.TrackVisibleObject(monster);
            tracking.AddObjectToBeDestroyed(monster);
            Assert.AreEqual(VisibilityUpdate.None, tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.None, out _, out _));
            tracking.TrackVisibleObject(monster);
            Assert.AreEqual(VisibilityUpdate.Position, tracking.RouteVisibilityUpdate(monster, VisibilityUpdate.None, out _, out _));
        }
    }
}
