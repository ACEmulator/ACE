using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using EnvCell = global::ACE.Physics.Common.EnvCell;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using Sphere = global::ACE.Physics.Common.Sphere;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The camera of a client that draws. Retail moves a sphere from the player to where the camera wants to be, as a viewer with perfect
    /// clip (SmartBox::update_viewer). The library has no camera: a host makes that move, with the calls used here.<para />
    /// These are the only tests that reach the code behind the two flags. There is nothing to compare with.
    /// </summary>
    [TestClass]
    public class ViewerTests
    {
        // retail: init_object(player, 92)
        private const ObjectInfoState ViewerState = ObjectInfoState.IsViewer | ObjectInfoState.PathClipped | ObjectInfoState.FreeRotate | ObjectInfoState.PerfectClip;

        // retail: viewer_sphere
        private static readonly Sphere ViewerSphere = new Sphere(Vector3.Zero, 0.3f);

        // from the player's place to its head
        private static readonly Vector3 Pivot = new Vector3(0, 0, 1.5f);

        private ClientRig rig;

        [TestInitialize]
        public void Setup()
        {
            rig = new ClientRig(850_000_000.0, 0x80060001);
        }

        [TestCleanup]
        public void Cleanup()
        {
            rig?.Dispose();
        }

        /// <summary>
        /// On open land the camera reaches a place in the air, and stops its own radius above the ground on the way to a place under it.
        /// </summary>
        [TestMethod]
        public void TheCameraStopsAtTheGround()
        {
            var player = rig.Place(96.0f);

            Assert.IsTrue(MoveCamera(player, new Vector3(0, -5, 1), ViewerState, out _, out var cell, out var shortBy), "the camera found no place in the air");

            Assert.IsNotNull(cell);
            Assert.AreEqual(0.0f, shortBy, 0.01f);

            Assert.IsTrue(MoveCamera(player, new Vector3(0, -5, -4), ViewerState, out var viewer, out cell, out _), "the camera found no place above the ground");

            Assert.IsNotNull(cell);
            Assert.AreEqual(ViewerSphere.Radius, viewer.Frame.Origin.Z - rig.World.GetLandblock(viewer.Cell).GetZ(viewer.Frame.Origin), 0.02f);
        }

        /// <summary>
        /// From places in dungeons the camera is sent six metres each way. It ends inside the cell it says it is in, and walls stop it.
        /// With perfect clip it is taken back to where it touches the wall, so it ends nearer the place sought than without, and never farther.
        /// </summary>
        [TestMethod]
        public void TheCameraGoesUpToTheWallsOfADungeon()
        {
            var ways = new List<Vector3>();

            for (var i = 0; i < 8; i++)
                ways.Add(new Vector3(MathF.Sin(i * MathF.PI / 4) * 6, MathF.Cos(i * MathF.PI / 4) * 6, 0));

            ways.Add(new Vector3(0, 0, 6));
            ways.Add(new Vector3(0, 0, -6));
            ways.Add(new Vector3(0, -3, 1));

            var moves = 0;
            var stopped = 0;
            var nearer = 0;

            foreach (var sample in Worlds.Samples().Where(s => s.Cells > 20).OrderByDescending(s => s.Cells).Take(6))
            {
                var stride = Math.Max(1, sample.Cells / 25);

                for (var i = 0; i < sample.Cells; i += stride)
                {
                    var player = PlaceIndoors((sample.Id & 0xFFFF0000) | (uint)(0x100 + i));

                    if (player == null)
                        continue;

                    foreach (var sought in ways)
                    {
                        Assert.IsTrue(MoveCamera(player, sought, ViewerState, out var viewer, out var cell, out var shortBy), "the camera found no place");

                        Assert.IsNotNull(cell, "the camera is in no cell");
                        Assert.IsTrue(cell.PointInCell(viewer.Frame.Origin), "the camera is outside its cell");

                        Assert.IsTrue(MoveCamera(player, sought, ViewerState & ~ObjectInfoState.PerfectClip, out _, out _, out var shortWithout), "the camera found no place without perfect clip");

                        Assert.IsTrue(shortBy <= shortWithout + 0.001f, "perfect clip stopped the camera earlier");

                        moves++;

                        if (shortBy > 0.05f)
                            stopped++;

                        if (shortBy < shortWithout - 0.001f)
                            nearer++;
                    }

                    player.DestroyObject();
                }
            }

            Console.WriteLine($"{moves} camera moves, {stopped} stopped by a wall, {nearer} nearer the wall with perfect clip");

            Assert.IsGreaterThan(100, moves);
            Assert.IsGreaterThan(moves / 4, stopped, "few camera moves met a wall");
            Assert.IsGreaterThan(stopped / 2, nearer, "perfect clip took few camera moves nearer the wall");
        }

        /// <summary>
        /// The camera's move, with the player's own frame as the pivot.
        /// retail: SmartBox::update_viewer
        /// </summary>
        /// <param name="sought">Where the camera wants to be, from the pivot, in the player's frame.</param>
        /// <param name="shortBy">How far from the place sought the camera ends.</param>
        private static bool MoveCamera(PhysicsObj player, Vector3 sought, ObjectInfoState state, out WorldPosition viewer, out ObjCell cell, out float shortBy)
        {
            var start = player.Position.Frame;

            start.Origin += start.LocalToGlobalVec(Pivot);

            var end = start;

            end.Origin = start.LocalToGlobal(sought);

            var transition = Transition.MakeTransition();

            transition.InitObject(player, state);
            transition.InitSphere(1, ViewerSphere, 1.0f);
            transition.InitPath(player.CurCell, new WorldPosition(player.CurCell.Id, start), new WorldPosition(player.CurCell.Id, end));

            var found = transition.FindValidPosition();

            viewer = transition.SpherePath.CurPos;
            cell = transition.SpherePath.CurCell;

            Transition.Release(transition);

            // both places in the frame of the player's landblock
            var landblocksEast = (int)(viewer.Cell >> 24) - (int)(player.CurCell.Id >> 24);
            var landblocksNorth = (int)((viewer.Cell >> 16) & 0xFF) - (int)((player.CurCell.Id >> 16) & 0xFF);

            shortBy = Vector3.Distance(viewer.Frame.Origin + new Vector3(landblocksEast, landblocksNorth, 0) * 192.0f, end.Origin);

            return found;
        }

        // a human at rest in the middle of an indoor cell, or null when it finds no floor there
        private PhysicsObj PlaceIndoors(uint cellId)
        {
            if (!(rig.World.GetLandCell(cellId) is EnvCell cell) || cell.CellStructure == null)
                return null;

            var middle = cell.Pos.Frame.LocalToGlobal(cell.CellStructure.PhysicsBsp.GetSphere().Center);

            var obj = new PhysicsObj(rig.World);

            obj.MakeAnimObject(ClientRig.Human, true);
            obj.SetObjectId(0x80060100);
            obj.SetMotionTableId(ClientRig.HumanMotionTable);
            obj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;
            obj.Position.Cell = cellId;

            if (obj.EnterWorld(new WorldPosition(cellId, new WorldFrame(middle, Quaternion.Identity))) && obj.CurCell != null)
            {
                for (var i = 0; i < 60; i++)
                    rig.Step(obj, ClientRig.Tick);

                if (ClientRig.IsOnTheGround(obj))
                    return obj;
            }

            obj.DestroyObject();

            return null;
        }
    }
}
