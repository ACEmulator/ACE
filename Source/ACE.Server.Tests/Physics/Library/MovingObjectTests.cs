using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader.FileTypes;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Physics.Common;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;

using OldLScape = global::ACE.Server.Physics.Common.LScape;
using OldPhysicsObj = global::ACE.Server.Physics.PhysicsObj;
using OldPosition = global::ACE.Server.Physics.Common.Position;
using OldSetPositionError = global::ACE.Server.Physics.Common.SetPositionError;
using OldTransition = global::ACE.Server.Physics.Animation.Transition;
using EnvCell = global::ACE.Physics.Common.EnvCell;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using Position = global::ACE.Entity.Position;
using SetPositionError = global::ACE.Physics.Common.SetPositionError;
using Transition = global::ACE.Physics.Common.Transition;
using WeenieObject = global::ACE.Physics.Common.WeenieObject;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Objects put into ACE.Server's world and into a world of the library at the same places, and moved in the same ways:
    /// after every step each one is in the same state in both.<para />
    /// The objects have no motion table and no script, so what moves them is what the tests do: steps through the world, speed and gravity, and placement.
    /// </summary>
    [TestClass]
    public class MovingObjectTests
    {
        private const double Tick = 1.0 / 60;

        private static readonly MethodInfo SetOldTime = typeof(Timers).GetProperty(nameof(Timers.PortalYearTicks), BindingFlags.Public | BindingFlags.Static).GetSetMethod(true);

        private static readonly PhysicsState[] States =
        {
            PhysicsState.Gravity | PhysicsState.ReportCollisions,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.Ethereal,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.Inelastic,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.Sledding,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.Missile | PhysicsState.AlignPath | PhysicsState.PathClipped,
            PhysicsState.ReportCollisions | PhysicsState.EdgeSlide,
        };

        private static readonly float[] Scales = { 1.0f, 1.0f, 0.7f, 1.4f };

        private PhysicsWorld world;
        private double now;
        private double oldTimeBefore;
        private uint nextGuid;
        private List<Pair> pairs;

        /// <summary>
        /// One object in both worlds.
        /// </summary>
        private sealed class Pair
        {
            public WorldObject WorldObject;
            public List<string> OldEvents;
            public OldPhysicsObj Old;
            public PhysicsObj New;
            public RigWeenie Weenie;
            public string What;
        }

        /// <summary>
        /// The server's world object, which notes what its physics object tells it.
        /// </summary>
        private sealed class RigObject : GenericObject
        {
            public readonly List<string> Events = new List<string>();

            public RigObject(Weenie weenie, ObjectGuid guid) : base(weenie, guid)
            {
            }

            public override void OnCollideObject(WorldObject target)
            {
                Events.Add($"hit {target.Guid.Full:X8}");
            }

            public override void OnCollideEnvironment()
            {
                Events.Add("hit the environment");
            }
        }

        /// <summary>
        /// The server's corpse, which its physics puts where it is told to be.
        /// </summary>
        private sealed class RigCorpse : Corpse
        {
            public readonly List<string> Events = new List<string>();

            public RigCorpse(Weenie weenie, ObjectGuid guid) : base(weenie, guid)
            {
            }

            public override void OnCollideObject(WorldObject target)
            {
                Events.Add($"hit {target.Guid.Full:X8}");
            }

            public override void OnCollideEnvironment()
            {
                Events.Add("hit the environment");
            }
        }

        /// <summary>
        /// The server's storage chest, which its physics puts where it is told to be.
        /// </summary>
        private sealed class RigStorage : Storage
        {
            public readonly List<string> Events = new List<string>();

            public RigStorage(Weenie weenie, ObjectGuid guid) : base(weenie, guid)
            {
            }

            public override void OnCollideObject(WorldObject target)
            {
                Events.Add($"hit {target.Guid.Full:X8}");
            }

            public override void OnCollideEnvironment()
            {
                Events.Add("hit the environment");
            }
        }

        private enum Kind
        {
            Object,
            Corpse,
            Storage,
        }

        /// <summary>
        /// The library's host object, which answers as the server's does for an object that is no creature, and notes the same things.
        /// </summary>
        private sealed class RigWeenie : WeenieObject
        {
            public readonly List<string> Events = new List<string>();

            private readonly uint id;
            private readonly Kind kind;

            public RigWeenie(uint id, Kind kind)
            {
                this.id = id;
                this.kind = kind;
            }

            public override string Name => "rig";

            public override bool IsCorpse => kind == Kind.Corpse;

            public override bool IsStorage => kind == Kind.Storage;

            public override void DoCollision(in ObjCollisionProfile profile, PhysicsObj target)
            {
                Hit(profile.Id, target);
            }

            public override void DoCollision(in AtkCollisionProfile profile, PhysicsObj target)
            {
                Hit(profile.Id, target);
            }

            private void Hit(uint profileId, PhysicsObj target)
            {
                // The server's host object drops a collision of an object with itself: the object that was run into is told so.
                // The profile is about the other object either way.
                if (target.Id != id)
                {
                    Assert.AreEqual(target.Id, profileId, "the profile is not about the object that was hit");

                    Events.Add($"hit {target.Id:X8}");
                }
                else
                    Assert.AreNotEqual(id, profileId, "the profile of the object that was run into is about itself");
            }

            public override void DoCollision(EnvCollisionProfile profile)
            {
                Events.Add("hit the environment");
            }
        }

        [TestInitialize]
        public void SetUp()
        {
            world = Worlds.Require();

            oldTimeBefore = Timers.PortalYearTicks;

            // a fixed start, so that every run sees the same times
            now = 500_000_000.0;
            SetTime();

            nextGuid = 0x80000100;
            pairs = new List<Pair>();
        }

        [TestCleanup]
        public void TearDown()
        {
            if (pairs != null)
            {
                foreach (var pair in pairs)
                {
                    if (pair.Old != null)
                        pair.Old.DestroyObject();

                    if (pair.New != null)
                        pair.New.DestroyObject();
                }
            }

            // without the dat files SetUp ends before it reads the server's time
            if (world != null)
                SetOldTime.Invoke(null, new object[] { oldTimeBefore });
        }

        private void SetTime()
        {
            SetOldTime.Invoke(null, new object[] { now });
            world.CurrentTime = now;
        }

        [TestMethod]
        public void ObjectsIndoors_AreMovedAsTheServers()
        {
            var inputs = new Inputs(41);
            var setups = ChooseSetups();

            foreach (var sample in Worlds.Samples().Where(s => s.Buildings == 0 && s.Cells > 100).OrderByDescending(s => s.Cells).Take(4))
            {
                var stride = Math.Max(1, sample.Cells / 70);

                for (var i = 0; i < sample.Cells; i += stride)
                {
                    var cell = world.GetLandCell((sample.Id & 0xFFFF0000) | (uint)(0x100 + i)) as EnvCell;

                    if (cell == null || cell.CellStructure == null)
                        continue;

                    // the middle of the cell: the object is put where it has room near it, and falls to the floor from there
                    var middle = Middle(cell);

                    Place(new Position(cell.Id, middle.X, middle.Y, middle.Z, 0, 0, 0, 1), inputs, setups);
                }
            }

            RunAll(inputs);
        }

        [TestMethod]
        public void ObjectsOutdoors_AreMovedAsTheServers()
        {
            var inputs = new Inputs(42);
            var setups = ChooseSetups();

            foreach (var sample in Worlds.Samples().OrderByDescending(s => s.Buildings).Take(4))
            {
                var landblock = world.GetLandblock(sample.Id);

                for (var i = 0; i < 60; i++)
                {
                    var point = new Vector3(inputs.Plain(2.0f, 190.0f), inputs.Plain(2.0f, 190.0f), 0);

                    point.Z = landblock.GetZ(point) + inputs.Plain(0.05f, 3.0f);

                    var cellId = LandDefs.GetOutdoorCell(sample.Id, point);
                    var heading = inputs.Upright();

                    Place(new Position(cellId, point.X, point.Y, point.Z, heading.X, heading.Y, heading.Z, heading.W), inputs, setups);
                }

                // and inside the buildings, from where they walk out through the doors
                var inside = 0;

                foreach (var building in landblock.Buildings)
                {
                    foreach (var cell in building.GetBuildingCells())
                    {
                        if (inside >= 30 || cell.CellStructure == null)
                            continue;

                        var middle = Middle(cell);

                        Place(new Position(cell.Id, middle.X, middle.Y, middle.Z, 0, 0, 0, 1), inputs, setups);

                        inside++;
                    }
                }
            }

            RunAll(inputs);
        }

        /// <summary>
        /// A corpse and a storage chest are put where they are told to be, with no search for room: in the air, in the ground, where another
        /// object is. They enter the world that way, and are put somewhere else that way.
        /// </summary>
        [TestMethod]
        public void CorpsesAndStorage_ArePutWhereTheyAreTold()
        {
            var inputs = new Inputs(43);
            var setups = ChooseSetups();
            var forced = 0;

            // outdoors, in threes at one place: an object that looks for room, and a corpse and a chest that do not
            var outdoors = Worlds.Samples().OrderByDescending(s => s.Buildings).First();
            var landblock = world.GetLandblock(outdoors.Id);

            for (var i = 0; i < 40; i++)
            {
                var point = new Vector3(inputs.Plain(2.0f, 190.0f), inputs.Plain(2.0f, 190.0f), 0);

                point.Z = landblock.GetZ(point) + (inputs.Chance(3) ? inputs.Plain(-1.5f, -0.2f) : inputs.Plain(0.05f, 3.0f));

                var cellId = LandDefs.GetOutdoorCell(outdoors.Id, point);
                var heading = inputs.Upright();

                foreach (var kind in new[] { Kind.Object, Kind.Corpse, Kind.Storage })
                    Place(new Position(cellId, point.X, point.Y, point.Z, heading.X, heading.Y, heading.Z, heading.W), inputs, setups, kind);
            }

            // indoors, off the middle of the cell, which can be in a wall
            var indoors = Worlds.Samples().Where(s => s.Buildings == 0 && s.Cells > 100).OrderByDescending(s => s.Cells).First();
            var stride = Math.Max(1, indoors.Cells / 40);

            for (var i = 0; i < indoors.Cells; i += stride)
            {
                var cell = world.GetLandCell((indoors.Id & 0xFFFF0000) | (uint)(0x100 + i)) as EnvCell;

                if (cell == null || cell.CellStructure == null)
                    continue;

                var place = Middle(cell) + new Vector3(inputs.Plain(-3.0f, 3.0f), inputs.Plain(-3.0f, 3.0f), inputs.Plain(-1.0f, 1.0f));

                foreach (var kind in new[] { Kind.Object, Kind.Corpse, Kind.Storage })
                    Place(new Position(cell.Id, place.X, place.Y, place.Z, 0, 0, 0, 1), inputs, setups, kind);
            }

            // a place where the object that looks for room found none, or was moved from
            for (var i = 0; i + 2 < pairs.Count; i += 3)
            {
                var searched = pairs[i];

                foreach (var told in new[] { pairs[i + 1], pairs[i + 2] })
                {
                    // a place that is in no cell is no place for a corpse either
                    if (told.New == null)
                        continue;

                    if (searched.New == null || Vector3.Distance(searched.New.Position.Frame.Origin, told.New.Position.Frame.Origin) > 0.01f)
                        forced++;
                }
            }

            Console.WriteLine($"{pairs.Count} objects, {pairs.Count(p => p.New == null)} found no place, {forced} corpses and chests put where an object had no room or was moved from");

            Assert.IsGreaterThan(40, forced);

            pairs.RemoveAll(p => p.Old == null);

            var updates = Simulate(2.0, inputs, throwObjects: false);

            var (teleports, noRoom) = Teleport(inputs, rounds: 4);

            updates += Simulate(2.0, inputs, throwObjects: false);

            var (moves, noWay, cellChanges) = Step(inputs, rounds: 6);

            Console.WriteLine($"{updates} updates that ran, {teleports} placements, {noRoom} without room, {moves} steps, {noWay} without a way, {cellChanges} into another cell");

            Assert.IsGreaterThan(100, teleports);

            // into no cell: it stays where it is
            var corpse = pairs.First(p => p.WorldObject is Corpse && p.New.CurCell != null);

            Assert.AreEqual((int)corpse.Old.ForceIntoCell(null, corpse.Old.Position), (int)corpse.New.ForceIntoCell(null, corpse.New.Position), corpse.What + " forced into no cell");

            AssertSame(corpse, "after it was forced into no cell");
        }

        /// <summary>
        /// An object that enters the world on the edge of a landblock, where there is no room for it, is not put into the next landblock:
        /// it does not enter.
        /// </summary>
        [TestMethod]
        public void ObjectsThatEnterOnAnEdge_StayInTheirLandblock()
        {
            var inputs = new Inputs(44);
            var setups = ChooseSetups();
            var sample = Worlds.Samples().OrderByDescending(s => s.Buildings).First();
            var landblock = world.GetLandblock(sample.Id);

            for (var i = 0; i < 40; i++)
            {
                var along = inputs.Plain(2.0f, 190.0f);
                var across = inputs.Chance(2) ? inputs.Plain(0.05f, 0.4f) : inputs.Plain(191.6f, 191.95f);
                var point = inputs.Chance(2) ? new Vector3(across, along, 0) : new Vector3(along, across, 0);

                point.Z = landblock.GetZ(point) + 0.05f;

                var cellId = LandDefs.GetOutdoorCell(sample.Id, point);

                // several at one place: all but the first have to look for room
                for (var j = 0; j < 5; j++)
                    Place(new Position(cellId, point.X, point.Y, point.Z, 0, 0, 0, 1), inputs, setups);
            }

            var entered = pairs.Where(p => p.New != null).ToList();

            Console.WriteLine($"{pairs.Count} objects, {entered.Count} entered");

            foreach (var pair in entered)
                Assert.AreEqual(sample.Id >> 16, pair.New.Position.Cell >> 16, pair.What + " entered another landblock");

            Assert.IsGreaterThan(10, pairs.Count - entered.Count);
        }

        /// <summary>
        /// An object that no host stands behind is moved as a creature is, as the retail client moves one with a null weenie
        /// (CMotionInterp::adjust_motion, contact_allows_move, get_jump_v_z). One with a host that is no creature is not.
        /// </summary>
        [TestMethod]
        public void AnObjectWithoutAHost_IsMovedAsACreature()
        {
            const uint WalkForward = (uint)MotionCommand.WalkForward;

            var withHost = new RigWeenie(0x80050011, Kind.Object);

            foreach (var host in new WeenieObject[] { null, withHost })
            {
                var obj = new PhysicsObj(world);

                obj.MakeAnimObject(0x02000001, true);
                obj.SetObjectId(0x80050010);

                if (host != null)
                    obj.SetWeenieObj(host);

                obj.SetMotionTableId(0x09000001);
                obj.State |= PhysicsState.Gravity;

                Assert.AreEqual(host != null, obj.HasWeenie);

                var interp = obj.MovementManager.MotionInterpreter;

                // the run key makes a walk a run
                var motion = WalkForward;
                var speed = 1.0f;

                interp.AdjustMotion(ref motion, ref speed, HoldKey.Run);
                Assert.AreEqual(host == null ? (uint)MotionCommand.RunForward : WalkForward, motion);

                // in the air it cannot start to walk
                Assert.IsTrue((obj.TransientState & TransientStateFlags.Contact) == 0);
                Assert.AreEqual(host != null, interp.ContactAllowsMove(WalkForward));

                // nor jump. The server's physics lets an object without a weenie jump in the air
                Assert.AreEqual(host == null, interp.JumpIsAllowed(0.5f, 0) == WeenieError.YouCantJumpWhileInTheAir);

                interp.JumpExtent = 0.5f;
                Assert.AreEqual(host == null ? 10.0f : 0.0f, interp.GetJumpVelocityZ());

                obj.DestroyObject();
            }
        }

        /// <summary>
        /// A missile passes over an ethereal object only when a host stands behind that object (retail: OBJECTINFO::missile_ignore).
        /// </summary>
        [TestMethod]
        public void AMissile_PassesOverAnEtherealObjectOnlyWhenItHasAHost()
        {
            var missile = new PhysicsObj(world);

            missile.MakeAnimObject(0x02000001, true);
            missile.SetObjectId(0x80050020);
            missile.State |= PhysicsState.Missile;

            var info = new ObjectInfo();

            info.Init(missile, ObjectInfoState.Default);

            var ethereal = new PhysicsObj(world);

            ethereal.MakeAnimObject(0x02000001, true);
            ethereal.SetObjectId(0x80050021);
            ethereal.State |= PhysicsState.Ethereal;

            Assert.IsFalse(info.MissileIgnore(ethereal), "an object without a host");

            ethereal.SetWeenieObj(new RigWeenie(0x80050021, Kind.Object));

            Assert.IsTrue(info.MissileIgnore(ethereal), "an object with a host");

            ethereal.State &= ~PhysicsState.Ethereal;

            Assert.IsFalse(info.MissileIgnore(ethereal), "an object that is not ethereal");

            missile.DestroyObject();
            ethereal.DestroyObject();
        }

        /// <summary>
        /// An object that is moved to where its host says it is, as a player is, stands in the cell it was moved into: others find it there.
        /// </summary>
        [TestMethod]
        public void AnObjectMovedByItsHost_IsFoundInItsNewCell()
        {
            var sample = Worlds.Samples().First(s => s.Buildings == 0 && s.Cells == 0);
            var landblock = world.GetLandblock(sample.Id);
            var point = new Vector3(60.0f, 84.0f, 0);

            point.Z = landblock.GetZ(point) + 0.05f;

            Place(new Position(LandDefs.GetOutdoorCell(sample.Id, point), point.X, point.Y, point.Z, 0, 0, 0, 1), new Inputs(45), new List<uint> { 0x02000001 });

            var pair = pairs.Single();

            Assert.IsNotNull(pair.New, "the object found no place");

            var cells = new HashSet<uint>();

            // 48 m, over the borders of two cells
            for (var i = 1; i <= 16; i++)
            {
                var place = point + new Vector3(i * 3.0f, 0, 0);

                place.Z = landblock.GetZ(place) + 0.05f;

                pair.Old.set_request_pos(place, Quaternion.Identity, null, pair.Old.CurCell.ID);
                pair.New.SetRequestPos(place, Quaternion.Identity, null, pair.New.CurCell.Id);

                Assert.IsTrue(pair.Old.update_object_server_new(), "the server's physics did not move it");
                Assert.IsTrue(pair.New.UpdateObjectServerNew(), "the library did not move it");

                Assert.IsTrue(pair.Old.ShadowObjects.Values.Any(s => s.Cell == pair.Old.CurCell), $"the server's physics: not in {pair.Old.CurCell.ID:X8} after step {i}");
                Assert.IsTrue(pair.New.ShadowObjects.Any(s => s.Cell == pair.New.CurCell), $"the library: not in {pair.New.CurCell.Id:X8} after step {i}");

                cells.Add(pair.New.CurCell.Id);
            }

            Assert.HasCount(3, cells);
        }

        /// <summary>
        /// An object under way allocates nothing: its entries in the cells it reaches into are kept from one step to the next.
        /// </summary>
        [TestMethod]
        public void AnObjectUnderWay_AllocatesNothing()
        {
            const uint Id = 0x80050001;

            var sample = Worlds.Samples().First(s => s.Buildings == 0 && s.Cells == 0);
            var landblock = world.GetLandblock(sample.Id);

            // half a metre from the border of a cell
            var point = new Vector3(71.5f, 96.0f, 0);

            point.Z = landblock.GetZ(point) + 0.05f;

            var cellId = LandDefs.GetOutdoorCell(sample.Id, point);
            var obj = PhysicsObj.MakeObject(world, 0x02000001, Id, true);

            obj.SetObjectId(Id);
            obj.SetMotionTableId(0);
            obj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;
            obj.Position.Cell = cellId;

            try
            {
                Assert.IsTrue(obj.EnterWorld(new WorldPosition(cellId, point, Quaternion.Identity)) && obj.CurCell != null, "the object found no place");

                // until every path has run once
                Walk(obj, 1800, out _, out _);

                var before = GC.GetAllocatedBytesForCurrentThread();

                Walk(obj, 1800, out var moved, out var cellChanges);

                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

                Console.WriteLine($"{moved} updates that moved the object, {cellChanges} into another cell, {bytes} bytes allocated");

                Assert.IsGreaterThan(400, moved);
                Assert.IsGreaterThan(3, cellChanges);
                Assert.AreEqual(0, bytes, "bytes allocated by the updates of an object under way");
            }
            finally
            {
                obj.DestroyObject();
            }
        }

        // pushed every half second: east for five seconds, then west
        private void Walk(PhysicsObj obj, int steps, out int moved, out int cellChanges)
        {
            moved = 0;
            cellChanges = 0;

            for (var step = 0; step < steps; step++)
            {
                now += Tick;
                world.CurrentTime = now;

                if (step % 30 == 0)
                    obj.SetVelocity(new Vector3(step / 300 % 2 == 0 ? 4.0f : -4.0f, 0, 0), true);

                var from = obj.Position;

                obj.UpdateObject();

                if (obj.Position.Frame.Origin != from.Frame.Origin)
                    moved++;

                if (obj.Position.Cell != from.Cell)
                    cellChanges++;
            }
        }

        private static Vector3 Middle(EnvCell cell)
        {
            return cell.Pos.Frame.LocalToGlobal(cell.CellStructure.PhysicsBsp.GetSphere().Center);
        }

        private void RunAll(Inputs inputs)
        {
            var placed = pairs.Count(p => p.Old != null);

            Console.WriteLine($"{pairs.Count} objects, {placed} found a place");

            Assert.IsGreaterThan(100, placed);

            pairs.RemoveAll(p => p.Old == null);

            // everything comes to rest
            var fallen = Simulate(3.0, inputs, throwObjects: false);

            var (moves, noWay, cellChanges) = Step(inputs, rounds: 30);

            var thrown = Simulate(8.0, inputs, throwObjects: true);

            var (teleports, noRoom) = Teleport(inputs, rounds: 3);

            var settled = Simulate(2.0, inputs, throwObjects: false);

            var (seeks, blocked) = Seek(inputs, rounds: 60);

            var volleys = Volley(inputs);

            settled += Simulate(2.0, inputs, throwObjects: false);

            var (sightChecks, seen) = SightChecks(inputs, rounds: 4);

            Console.WriteLine($"{moves} steps, {noWay} without a way, {cellChanges} into another cell");
            Console.WriteLine($"{seeks} steps towards an object or a building, {blocked} stopped short");
            Console.WriteLine($"{volleys} objects thrown at another as missiles");
            Console.WriteLine($"{fallen + thrown + settled} updates that ran, {teleports} placements, {noRoom} without room");
            Console.WriteLine($"{sightChecks} sight checks, {seen} that reached the object looked at");
            Console.WriteLine($"{pairs.Sum(p => p.Weenie.Events.Count)} collisions reported in all");

            Assert.IsGreaterThan(1000, moves);
            Assert.IsGreaterThan(cellChanges, moves);
            Assert.IsGreaterThan(0, cellChanges);
        }

        /// <summary>
        /// The setups the objects are made from: ones that collide as spheres and can be moved, ones that are cylinders, and ones with a collision tree.
        /// None has a script or a motion table of its own.
        /// </summary>
        private List<uint> ChooseSetups()
        {
            var data = world.Data;

            var spheres = new List<uint>();
            var cylinders = new List<uint>();
            var trees = new List<uint>();

            foreach (var id in data.PortalDat.AllFiles.Keys.Where(k => k >> 24 == 0x02).OrderBy(k => k))
            {
                if (spheres.Count >= 10 && cylinders.Count >= 4 && trees.Count >= 3)
                    break;

                var setup = data.PortalDat.ReadFromDat<SetupModel>(id);

                if (setup.DefaultScript != 0 || setup.DefaultMotionTable != 0 || setup.DefaultAnimation != 0 || setup.Parts.Count == 0)
                    continue;

                if (setup.Spheres.Count > 0 && setup.Spheres.All(s => s.Radius > 0.1f && s.Radius < 1.2f))
                {
                    if (spheres.Count < 10)
                        spheres.Add(id);
                }
                else if (setup.CylSpheres.Count > 0 && setup.CylSpheres.All(c => c.Radius > 0.1f && c.Radius < 1.5f))
                {
                    if (cylinders.Count < 4)
                        cylinders.Add(id);
                }
                else if (setup.Spheres.Count == 0 && setup.CylSpheres.Count == 0 && trees.Count < 3 && setup.Radius < 2.0f)
                {
                    if (data.GetSetup(id).PartIds.Any(p => data.GetGfxObj(p).PhysicsBsp != null))
                        trees.Add(id);
                }
            }

            Console.WriteLine($"setups: spheres {Hex(spheres)}; cylinders {Hex(cylinders)}; collision trees {Hex(trees)}");

            Assert.IsGreaterThan(3, spheres.Count);

            // most objects can be moved
            var all = new List<uint>();

            for (var i = 0; i < 3; i++)
                all.AddRange(spheres);

            all.AddRange(cylinders);
            all.AddRange(trees);

            return all;
        }

        private static string Hex(List<uint> ids)
        {
            return string.Join(" ", ids.Select(id => id.ToString("X8")));
        }

        /// <summary>
        /// Makes an object in both worlds as the server makes the physics object of a world object, and puts both into their worlds.
        /// </summary>
        private void Place(Position location, Inputs inputs, List<uint> setups, Kind kind = Kind.Object)
        {
            var guid = nextGuid++;
            var setupId = setups[inputs.Int(setups.Count)];
            var state = States[inputs.Int(States.Length)];
            var scale = Scales[inputs.Int(Scales.Length)];

            var weenie = new Weenie
            {
                WeenieClassId = 1,
                ClassName = "rig",
                WeenieType = kind == Kind.Corpse ? WeenieType.Corpse : kind == Kind.Storage ? WeenieType.Storage : WeenieType.Generic,
                PropertiesDID = new Dictionary<PropertyDataId, uint> { [PropertyDataId.Setup] = setupId },
                PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.PhysicsState] = (int)state },
                PropertiesFloat = new Dictionary<PropertyFloat, double> { [PropertyFloat.DefaultScale] = scale },
                PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "rig" },
                PropertiesBool = new Dictionary<PropertyBool, bool>(),
            };

            var pair = new Pair { What = $"{(kind == Kind.Object ? "object" : kind == Kind.Corpse ? "corpse" : "storage")} {guid:X8} of setup {setupId:X8}" };

            // the server: as Landblock.AddWorldObjectInternal does
            WorldObject wo;

            switch (kind)
            {
                case Kind.Corpse:
                {
                    var corpse = new RigCorpse(weenie, new ObjectGuid(guid));

                    pair.OldEvents = corpse.Events;
                    wo = corpse;
                    break;
                }

                case Kind.Storage:
                {
                    var storage = new RigStorage(weenie, new ObjectGuid(guid));

                    pair.OldEvents = storage.Events;
                    wo = storage;
                    break;
                }

                default:
                {
                    var generic = new RigObject(weenie, new ObjectGuid(guid));

                    pair.OldEvents = generic.Events;
                    wo = generic;
                    break;
                }
            }

            // the cell of a place in a dungeon is corrected by the server before the physics sees it; the library gets the corrected place
            WorldObject.AdjustDungeon(location);

            wo.Location = new Position(location);
            wo.InitPhysicsObj();

            var old = wo.PhysicsObj;

            // the library: the calls of WorldObject.InitPhysicsObj
            var obj = PhysicsObj.MakeObject(world, setupId, guid, true);

            pair.Weenie = new RigWeenie(guid, kind);

            obj.SetObjectId(guid);
            obj.SetWeenieObj(pair.Weenie);
            obj.SetMotionTableId(0);
            obj.SetScaleStatic(scale);
            obj.State = old.State;

            // a storage chest is given a little speed by its host, so that it falls to the ground
            if (wo.BumpVelocity)
                obj.Velocity = new Vector3(0, 0, 0.5f);

            SameObjects.Assert(old, obj, pair.What + " when made");

            var oldPlaced = wo.AddPhysicsObj() && wo.PhysicsObj != null && wo.PhysicsObj.CurCell != null;

            // the calls of WorldObject.AddPhysicsObj
            var cell = world.GetLandCell(location.Cell);
            var placed = false;

            if (cell != null)
            {
                obj.Position.Cell = cell.Id;

                placed = obj.EnterWorld(new WorldPosition(cell.Id, location.Pos, location.Rotation)) && obj.CurCell != null;

                if (!placed)
                    obj.DestroyObject();
            }

            SameBits.Assert(oldPlaced, placed, pair.What + " found a place");

            pair.WorldObject = wo;

            if (placed)
            {
                pair.Old = wo.PhysicsObj;
                pair.New = obj;

                AssertSame(pair, "when placed");
            }

            pairs.Add(pair);
        }

        private static void AssertSame(Pair pair, string when)
        {
            SameObjects.Assert(pair.Old, pair.New, $"{pair.What} {when}");

            var expected = string.Join(", ", pair.OldEvents);
            var actual = string.Join(", ", pair.Weenie.Events);

            SameBits.Assert(expected, actual, $"{pair.What} {when}: what its host was told");
        }

        /// <summary>
        /// The clock runs and every object is updated, as the server updates an object that is no creature.
        /// </summary>
        /// <returns>How many updates did something.</returns>
        private int Simulate(double seconds, Inputs inputs, bool throwObjects)
        {
            var ran = 0;
            var steps = (int)(seconds / Tick);

            for (var step = 0; step < steps; step++)
            {
                now += Tick;
                SetTime();

                foreach (var pair in pairs)
                {
                    if (throwObjects && inputs.Chance(90))
                    {
                        var velocity = new Vector3(inputs.Plain(-8.0f, 8.0f), inputs.Plain(-8.0f, 8.0f), inputs.Plain(-1.0f, 7.0f));

                        pair.Old.set_velocity(velocity, true);
                        pair.New.SetVelocity(velocity, true);
                    }

                    var expected = pair.Old.update_object();
                    var actual = pair.New.UpdateObject();

                    SameBits.Assert(expected, actual, $"{pair.What} update at {now:R} ran");
                    SameBits.Assert(pair.Old.UpdateTime, pair.New.UpdateTime, $"{pair.What} update time at {now:R}");

                    AssertSame(pair, $"after the update at {now:R}");

                    if (actual)
                        ran++;
                }
            }

            return ran;
        }

        /// <summary>
        /// Every object is moved by random steps through the world, with the two calls that the update of an object makes.
        /// </summary>
        private (int Moves, int NoWay, int CellChanges) Step(Inputs inputs, int rounds)
        {
            int moves = 0, noWay = 0, cellChanges = 0;

            for (var round = 0; round < rounds; round++)
            {
                foreach (var pair in pairs)
                {
                    // most steps are short, some are long enough to cross a portal or to run into a wall
                    var length = inputs.Chance(10) ? 6.0f : inputs.Plain(0.0f, 1.5f);
                    var angle = inputs.Plain(0.0f, MathF.Tau);

                    var newPos = pair.New.Position;

                    newPos.Frame.Origin += new Vector3(MathF.Cos(angle) * length, MathF.Sin(angle) * length, inputs.Chance(6) ? inputs.Plain(-1.0f, 1.0f) : 0);
                    newPos.Frame.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle);

                    var cellBefore = pair.New.Position.Cell;

                    moves++;

                    if (!MoveTo(pair, newPos, $"{pair.What} step {round} to {newPos.Frame.Origin}"))
                        noWay++;

                    if (pair.New.Position.Cell != cellBefore)
                        cellChanges++;
                }
            }

            return (moves, noWay, cellChanges);
        }

        /// <summary>
        /// One step through the world, with the two calls that the update of an object makes.
        /// </summary>
        /// <returns>Whether there was a way.</returns>
        private static bool MoveTo(Pair pair, WorldPosition newPos, string what)
        {
            var oldTransit = pair.Old.transition(pair.Old.Position, Inputs.Old(newPos), false);
            var transit = pair.New.FindTransition(pair.New.Position, newPos, false);

            SameBits.Assert(oldTransit != null, transit != null, what + " found a way");

            if (transit == null)
                return false;

            AssertSame(oldTransit, transit, what);

            var found = transit.SpherePath.CurCell != null;

            if (found)
            {
                pair.Old.SetPositionInternal(oldTransit);
                pair.New.SetPositionInternal(transit);
            }

            OldTransition.Release(oldTransit);
            Transition.Release(transit);

            AssertSame(pair, "after " + what);

            return found;
        }

        /// <summary>
        /// Every object walks towards another object, a building, or something that stands in its landblock, and so runs into it.
        /// </summary>
        private (int Moves, int Blocked) Seek(Inputs inputs, int rounds)
        {
            int moves = 0, blocked = 0;

            var places = new Dictionary<uint, List<WorldPosition>>();
            var goals = new WorldPosition?[pairs.Count];

            for (var round = 0; round < rounds; round++)
            {
                for (var i = 0; i < pairs.Count; i++)
                {
                    var pair = pairs[i];
                    var pos = pair.New.Position;

                    if (pair.New.CurCell == null)
                        continue;

                    if (goals[i] == null || inputs.Chance(15))
                        goals[i] = ChooseGoal(pair, inputs, places);

                    if (goals[i] == null)
                        continue;

                    var offset = pos.GetOffset(goals[i].Value);

                    offset.Z = 0;

                    var dist = offset.Length();

                    if (dist < 0.2f)
                    {
                        goals[i] = null;
                        continue;
                    }

                    var step = Math.Min(dist, inputs.Plain(0.2f, 1.2f));
                    var direction = offset / dist;
                    var before = pos.Frame.Origin;

                    var newPos = pos;

                    newPos.Frame.Origin += direction * step;
                    newPos.Frame.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(direction.Y, direction.X));

                    moves++;

                    var moved = MoveTo(pair, newPos, $"{pair.What} seek {round} to {newPos.Frame.Origin}");

                    if (!moved || Vector3.Distance(before, pair.New.Position.Frame.Origin) < step * 0.5f && pair.New.Position.Cell == pos.Cell)
                    {
                        blocked++;

                        if (inputs.Chance(4))
                            goals[i] = null;
                    }
                }
            }

            return (moves, blocked);
        }

        /// <summary>
        /// Another of the objects in the same landblock, or something of the landblock itself that is near.
        /// </summary>
        private WorldPosition? ChooseGoal(Pair pair, Inputs inputs, Dictionary<uint, List<WorldPosition>> places)
        {
            var pos = pair.New.Position;
            var block = pos.Cell >> 16;

            if (inputs.Chance(2))
            {
                var other = Nearest(pair, 40.0f);

                if (other != null && inputs.Chance(2))
                    return other.New.Position;

                for (var tries = 0; tries < 8; tries++)
                {
                    other = pairs[inputs.Int(pairs.Count)];

                    if (other != pair && other.New.CurCell != null && other.New.Position.Cell >> 16 == block)
                        return other.New.Position;
                }
            }

            if (!places.TryGetValue(block, out var list))
            {
                list = new List<WorldPosition>();

                var landblock = world.GetLandblock((block << 16) | 0xFFFF);

                if (landblock != null)
                {
                    foreach (var building in landblock.Buildings)
                    {
                        list.Add(building.Position);

                        // the rooms of a building, which an object outside reaches through a door or not at all
                        foreach (var cell in building.GetBuildingCells())
                        {
                            if (cell.CellStructure != null)
                                list.Add(new WorldPosition(cell.Id, Middle(cell), Quaternion.Identity));
                        }
                    }

                    foreach (var obj in landblock.StaticObjects)
                        list.Add(obj.Position);

                    foreach (var obj in landblock.Scenery)
                        list.Add(obj.Position);

                    foreach (var cell in landblock.GetEnvCells())
                    {
                        if (cell.StaticObjects == null)
                            continue;

                        foreach (var obj in cell.StaticObjects)
                            list.Add(obj.Position);
                    }
                }

                places.Add(block, list);
            }

            if (list.Count == 0)
                return null;

            // the nearest of a few
            WorldPosition? best = null;
            var bestDistance = float.MaxValue;

            for (var tries = 0; tries < 4; tries++)
            {
                var place = list[inputs.Int(list.Count)];
                var distance = pos.Distance(place);

                if (distance < bestDistance)
                {
                    best = place;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private Pair Nearest(Pair pair, float within)
        {
            Pair best = null;
            var bestDistance = within;

            foreach (var other in pairs)
            {
                if (other == pair || other.New.CurCell == null || other.New.Position.Cell >> 16 != pair.New.Position.Cell >> 16)
                    continue;

                var distance = pair.New.Position.Distance(other.New.Position);

                if (distance < bestDistance)
                {
                    best = other;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>
        /// Every third object is thrown as a missile at the object nearest to it, and the clock runs until it has hit or missed.
        /// </summary>
        private int Volley(Inputs inputs)
        {
            const PhysicsState missile = PhysicsState.Missile | PhysicsState.AlignPath | PhysicsState.PathClipped;

            var thrown = 0;

            for (var volley = 0; volley < 3; volley++)
            {
                for (var i = volley; i < pairs.Count; i += 3)
                {
                    var pair = pairs[i];

                    if (pair.New.CurCell == null)
                        continue;

                    var target = Nearest(pair, 12.0f);

                    if (target == null)
                        continue;

                    var offset = pair.New.Position.GetOffset(target.New.Position);
                    var dist = offset.Length();

                    if (dist < 0.05f)
                        continue;

                    // a little upwards, against the fall on the way
                    var velocity = offset / dist * inputs.Plain(8.0f, 20.0f) + new Vector3(0, 0, inputs.Plain(0.0f, 2.0f));

                    pair.Old.State |= missile;
                    pair.New.State |= missile;

                    pair.Old.set_velocity(velocity, true);
                    pair.New.SetVelocity(velocity, true);

                    thrown++;
                }

                Simulate(2.5, inputs, throwObjects: false);
            }

            return thrown;
        }

        /// <summary>
        /// Whether one object sees another, found as the server's world object finds it: an arrow that is no object of the world flies from the one to the other.
        /// </summary>
        private (int Checks, int Seen) SightChecks(Inputs inputs, int rounds)
        {
            int checks = 0, seen = 0;

            for (var round = 0; round < rounds; round++)
            {
                foreach (var pair in pairs)
                {
                    if (pair.New.CurCell == null)
                        continue;

                    Pair target = null;

                    if (inputs.Chance(2))
                        target = Nearest(pair, 60.0f);

                    for (var tries = 0; target == null && tries < 8; tries++)
                    {
                        var other = pairs[inputs.Int(pairs.Count)];

                        if (other != pair && other.New.CurCell != null && other.New.Position.Cell >> 16 == pair.New.Position.Cell >> 16)
                            target = other;
                    }

                    if (target == null)
                        continue;

                    var what = $"{pair.What} looks at {target.What}";

                    var oldSight = OldPhysicsObj.makeObject(0x02000124, 0, false, true);
                    var sight = PhysicsObj.MakeObject(world, 0x02000124, 0, false, true);

                    oldSight.State |= PhysicsState.Missile;
                    sight.State |= PhysicsState.Missile;

                    SameBits.Assert(oldSight.GetHeight(), sight.GetHeight(), what + ": the arrow's height");
                    SameBits.Assert(oldSight.GetPhysicsRadius(), sight.GetPhysicsRadius(), what + ": the arrow's radius");

                    var startPos = pair.New.Position;
                    var targetPos = target.New.Position;

                    // eye level
                    startPos.Frame.Origin.Z += pair.New.GetHeight() - sight.GetHeight();
                    targetPos.Frame.Origin.Z += target.New.GetHeight() - sight.GetHeight();

                    var direction = Vector3.Normalize(targetPos.Frame.Origin - startPos.Frame.Origin);

                    startPos.Frame.Origin += direction * (pair.New.GetPhysicsRadius() + sight.GetPhysicsRadius());

                    oldSight.CurCell = pair.Old.CurCell;
                    oldSight.ProjectileTarget = target.Old;

                    sight.CurCell = pair.New.CurCell;
                    sight.ProjectileTarget = target.New;

                    var oldTransit = oldSight.transition(Inputs.Old(startPos), Inputs.Old(targetPos), false);
                    var transit = sight.FindTransition(startPos, targetPos, false);

                    oldSight.DestroyObject();
                    sight.DestroyObject();

                    checks++;

                    SameBits.Assert(oldTransit != null, transit != null, what + " found a way");

                    if (transit == null)
                        continue;

                    AssertSame(oldTransit, transit, what);

                    if (transit.CollisionInfo.CollideObject.Any(o => o.Id == target.New.Id))
                        seen++;

                    OldTransition.Release(oldTransit);
                    Transition.Release(transit);

                    AssertSame(pair, "after " + what);
                    AssertSame(target, "after " + what);
                }
            }

            return (checks, seen);
        }

        /// <summary>
        /// Every object is put where another one is, with and without leave to be moved aside.
        /// </summary>
        private (int Placements, int NoRoom) Teleport(Inputs inputs, int rounds)
        {
            int placements = 0, noRoom = 0;

            for (var round = 0; round < rounds; round++)
            {
                foreach (var pair in pairs)
                {
                    var target = pairs[inputs.Int(pairs.Count)];
                    var sliding = !inputs.Chance(3);

                    var pos = target.New.Position;

                    if (pos.Cell == 0 || pair.New.CurCell == null)
                        continue;

                    pos.Frame.Origin += new Vector3(inputs.Plain(-0.5f, 0.5f), inputs.Plain(-0.5f, 0.5f), inputs.Plain(0.0f, 0.5f));

                    var what = $"{pair.What} put at {pos.Cell:X8} {pos.Frame.Origin} (sliding {sliding})";

                    var expected = pair.Old.SetPositionSimple(Inputs.Old(pos), sliding);
                    var actual = pair.New.SetPositionSimple(pos, sliding);

                    SameBits.Assert((int)expected, (int)actual, what + " result");

                    placements++;

                    if (actual != SetPositionError.OK)
                        noRoom++;

                    AssertSame(pair, "after " + what);
                }
            }

            return (placements, noRoom);
        }

        private static void AssertSame(OldTransition expected, Transition actual, string what)
        {
            var expectedPath = expected.SpherePath;
            var actualPath = actual.SpherePath;

            SameBits.Assert(expectedPath.CurCell == null ? 0 : expectedPath.CurCell.ID, actualPath.CurCell == null ? 0 : actualPath.CurCell.Id, what + " ends in cell");
            SameBits.Assert(expectedPath.CurPos, actualPath.CurPos, what + " ends at");

            var expectedInfo = expected.CollisionInfo;
            var actualInfo = actual.CollisionInfo;

            SameBits.Assert(expectedInfo.ContactPlaneValid, actualInfo.ContactPlaneValid, what + " contact plane valid");
            SameBits.Assert(expectedInfo.ContactPlane, actualInfo.ContactPlane, what + " contact plane");
            SameBits.Assert(expectedInfo.ContactPlaneCellID, actualInfo.ContactPlaneCellId, what + " contact plane cell");
            SameBits.Assert(expectedInfo.ContactPlaneIsWater, actualInfo.ContactPlaneIsWater, what + " contact plane is water");
            SameBits.Assert(expectedInfo.LastKnownContactPlaneValid, actualInfo.LastKnownContactPlaneValid, what + " last known contact plane valid");
            SameBits.Assert(expectedInfo.LastKnownContactPlane, actualInfo.LastKnownContactPlane, what + " last known contact plane");
            SameBits.Assert(expectedInfo.SlidingNormalValid, actualInfo.SlidingNormalValid, what + " sliding normal valid");
            SameBits.Assert(expectedInfo.SlidingNormal, actualInfo.SlidingNormal, what + " sliding normal");
            SameBits.Assert(expectedInfo.CollisionNormalValid, actualInfo.CollisionNormalValid, what + " collision normal valid");
            SameBits.Assert(expectedInfo.CollisionNormal, actualInfo.CollisionNormal, what + " collision normal");
            SameBits.Assert(expectedInfo.CollidedWithEnvironment, actualInfo.CollidedWithEnvironment, what + " collided with the environment");
            SameBits.Assert(expectedInfo.FramesStationaryFall, actualInfo.FramesStationaryFall, what + " frames stationary");

            var expectedObjects = string.Join(" ", expectedInfo.CollideObject.Select(o => o.ID.ToString("X8")));
            var actualObjects = string.Join(" ", actualInfo.CollideObject.Select(o => o.Id.ToString("X8")));

            SameBits.Assert(expectedObjects, actualObjects, what + " objects run into");

            var expectedCells = string.Join(" ", expected.CellArray.Cells.Keys.Select(k => k.ToString("X8")));
            var actualCells = string.Join(" ", actual.CellArray.Cells.Keys.Select(k => k.ToString("X8")));

            SameBits.Assert(expectedCells, actualCells, what + " cells on the way");
        }
    }
}
