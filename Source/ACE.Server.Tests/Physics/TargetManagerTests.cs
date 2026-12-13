using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Physics;
using ACE.Server.Physics.Combat;
using ACE.Server.Physics.Common;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class TargetManagerTests
    {
        /// <summary>
        /// A target that never sends an update (here: no object has its ID) times out after 10 seconds.
        /// Until it does, the target's position is null.
        /// </summary>
        [TestMethod]
        public void TargetManager_TargetWithoutUpdate_TimesOut()
        {
            var obj = new PhysicsObj { ID = 0x50000001, WeenieObj = WeenieObject.DummyObject };
            var manager = new TargetManager(obj);

            manager.SetTarget(0, 0x50000002, 0.5f, 0.0);

            Assert.AreEqual(TargetStatus.Undefined, manager.TargetInfo.Status);
            Assert.IsNull(manager.TargetInfo.TargetPosition);

            manager.HandleTargetting();

            Assert.AreEqual(TargetStatus.Undefined, manager.TargetInfo.Status);

            // more than 10 seconds later
            manager.TargetInfo.LastUpdateTime -= 11.0;
            manager.LastUpdateTime -= 1.0;

            manager.HandleTargetting();

            Assert.AreEqual(TargetStatus.TimedOut, manager.TargetInfo.Status);
            Assert.AreEqual(PhysicsTimer.CurrentTime, manager.LastUpdateTime);
        }
    }
}
