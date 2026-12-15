using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Physics;
using ACE.Server.Physics.Animation;
using ACE.Server.Physics.Combat;
using ACE.Server.Physics.Common;
using ACE.Server.Physics.Managers;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class TargetManagerTests
    {
        private const uint Cell = 0x01D90105;
        private const uint WatcherId = 0x50000011;
        private const uint TargetId = 0x50000012;

        /// <summary>
        /// An object that the others can find by its ID, as an object in the world is
        /// </summary>
        private static PhysicsObj Make(uint id, Vector3 origin)
        {
            var obj = new PhysicsObj { ID = id, WeenieObj = WeenieObject.DummyObject };
            obj.Position.ObjCellID = Cell;
            obj.Position.Frame.Origin = origin;
            ServerObjectManager.AddServerObject(obj);
            return obj;
        }

        [TestCleanup]
        public void Cleanup()
        {
            ServerObjectManager.ServerObjects.TryRemove(WatcherId, out _);
            ServerObjectManager.ServerObjects.TryRemove(TargetId, out _);
        }

        /// <summary>
        /// The target's next check sends an update, whatever the time of its last one
        /// </summary>
        private static void CheckWatchers(PhysicsObj target)
        {
            target.TargetManager.LastUpdateTime -= 1.0;
            target.TargetManager.HandleTargetting();
        }

        /// <summary>
        /// A watcher gets the target's position when it sets the target, and again when the target has moved further than the radius.
        /// Between updates, what the watcher and the target keep does not follow the target.
        /// </summary>
        [TestMethod]
        public void TargetManager_Update_GivesPositionsThatDoNotFollowTheTarget()
        {
            var watcher = Make(WatcherId, new Vector3(0, 20, 0));
            var target = Make(TargetId, new Vector3(10, 20, 0));

            watcher.set_target(0, TargetId, 0.5f, 0.0);

            var info = watcher.TargetManager.TargetInfo;
            var voyeur = target.TargetManager.VoyeurTable[WatcherId];

            Assert.AreEqual(TargetStatus.OK, info.Status);
            Assert.AreEqual(Cell, info.TargetPosition.ObjCellID);
            Assert.AreEqual(new Vector3(10, 20, 0), info.TargetPosition.Frame.Origin);
            Assert.AreEqual(new Vector3(10, 20, 0), info.InterpolatedPosition.Frame.Origin);
            Assert.AreEqual(Vector3.UnitX, info.InterpolatedHeading);
            Assert.AreEqual(Cell, voyeur.LastSentPosition.ObjCellID);
            Assert.AreEqual(new Vector3(10, 20, 0), voyeur.LastSentPosition.Frame.Origin);

            // the target moves less than the radius: no update
            target.Position.Frame.Origin = new Vector3(10.25f, 20, 0);
            CheckWatchers(target);

            Assert.AreSame(info, watcher.TargetManager.TargetInfo);
            Assert.AreEqual(new Vector3(10, 20, 0), info.TargetPosition.Frame.Origin);
            Assert.AreEqual(new Vector3(10, 20, 0), info.InterpolatedPosition.Frame.Origin);
            Assert.AreEqual(new Vector3(10, 20, 0), voyeur.LastSentPosition.Frame.Origin);

            // further than the radius, and into another cell: an update
            target.Position.ObjCellID = Cell + 1;
            target.Position.Frame.Origin = new Vector3(30, 20, 0);
            target.Position.Frame.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.0f);
            CheckWatchers(target);

            var update = watcher.TargetManager.TargetInfo;

            Assert.AreEqual(Cell + 1, update.TargetPosition.ObjCellID);
            Assert.AreEqual(target.Position.Frame, update.TargetPosition.Frame);
            Assert.AreEqual(target.Position.Frame, update.InterpolatedPosition.Frame);
            Assert.AreEqual(Cell + 1, voyeur.LastSentPosition.ObjCellID);
            Assert.AreEqual(target.Position.Frame, voyeur.LastSentPosition.Frame);
            Assert.AreSame(voyeur, target.TargetManager.VoyeurTable[WatcherId]);

            // the target moves on: the last update stays what it was
            target.Position.Frame.Origin = new Vector3(30.25f, 20, 0);

            Assert.AreEqual(new Vector3(30, 20, 0), update.TargetPosition.Frame.Origin);
            Assert.AreEqual(new Vector3(30, 20, 0), update.InterpolatedPosition.Frame.Origin);
            Assert.AreEqual(new Vector3(30, 20, 0), voyeur.LastSentPosition.Frame.Origin);
        }

        /// <summary>
        /// An object that sticks to a target keeps the position of the last update, not the target's own Position
        /// </summary>
        [TestMethod]
        public void TargetManager_Update_GivesStickyManagerAPositionThatDoesNotFollowTheTarget()
        {
            var watcher = Make(WatcherId, new Vector3(0, 20, 0));
            var target = Make(TargetId, new Vector3(10, 20, 0));

            watcher.PositionManager = PositionManager.Create(watcher);
            watcher.PositionManager.StickTo(TargetId, 0.5f, 1.0f);

            var sticky = watcher.PositionManager.StickyManager;

            Assert.IsTrue(sticky.Initialized);
            Assert.AreEqual(Cell, sticky.TargetPosition.ObjCellID);
            Assert.AreEqual(new Vector3(10, 20, 0), sticky.TargetPosition.Frame.Origin);

            target.Position.Frame.Origin = new Vector3(40, 20, 0);

            Assert.AreEqual(new Vector3(10, 20, 0), sticky.TargetPosition.Frame.Origin);

            CheckWatchers(target);

            Assert.AreEqual(new Vector3(40, 20, 0), sticky.TargetPosition.Frame.Origin);

            target.Position.Frame.Origin = new Vector3(40.25f, 20, 0);

            Assert.AreEqual(new Vector3(40, 20, 0), sticky.TargetPosition.Frame.Origin);
        }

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
