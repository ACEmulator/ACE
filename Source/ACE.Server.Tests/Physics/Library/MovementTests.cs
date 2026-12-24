using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Threading;

using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Physics.Common;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;

using OldInterpretedMotionState = global::ACE.Server.Physics.Animation.InterpretedMotionState;
using OldLandblock = global::ACE.Server.Physics.Common.Landblock;
using OldLScape = global::ACE.Server.Physics.Common.LScape;
using OldMovementParamFlags = global::ACE.Server.Physics.Animation.MovementParamFlags;
using OldObjectMaint = global::ACE.Server.Physics.Common.ObjectMaint;
using OldMovementParameters = global::ACE.Server.Physics.Animation.MovementParameters;
using OldPhysicsObj = global::ACE.Server.Physics.PhysicsObj;
using OldRawMotionState = global::ACE.Server.Physics.Animation.RawMotionState;
using OldSetPosition = global::ACE.Server.Physics.Common.SetPosition;
using OldSetPositionFlags = global::ACE.Server.Physics.Common.SetPositionFlags;
using OldTransientStateFlags = global::ACE.Server.Physics.TransientStateFlags;
using EnvCell = global::ACE.Physics.Common.EnvCell;
using InterpretedMotionState = global::ACE.Physics.Common.InterpretedMotionState;
using MovementParameters = global::ACE.Physics.Common.MovementParameters;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using Position = global::ACE.Entity.Position;
using RawMotionState = global::ACE.Physics.Common.RawMotionState;
using TransientStateFlags = global::ACE.Physics.Common.TransientStateFlags;
using WeenieObject = global::ACE.Physics.Common.WeenieObject;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Creatures put into ACE.Server's world and into a world of the library at the same places, and told the same things: to walk to a place,
    /// to run to another creature and stay beside it, to turn, to change stance, to play a motion, to move as a player's keys ask, to jump, to stop.
    /// After every call and every update each one is in the same state in both, and its host has been told the same things.<para />
    /// The calls are the ones ACE.Server's game code makes, in the way it makes them, and the calls of the motion interpreter that only a client makes.
    /// </summary>
    [TestClass]
    public partial class MovementTests
    {
        private const double Tick = 1.0 / 60;

        private static readonly MethodInfo SetOldTime = typeof(Timers).GetProperty(nameof(Timers.PortalYearTicks), BindingFlags.Public | BindingFlags.Static).GetSetMethod(true);

        private static readonly FieldInfo OldAdjacents = typeof(OldLandblock).GetField("adjacents", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo RandomOfThread = typeof(ThreadSafeRandom).GetField("random", BindingFlags.NonPublic | BindingFlags.Static);

        /// <summary>
        /// The choices a placement has, alone and together. A request with Scatter is tried around the place when the place itself has no room.
        /// </summary>
        private static readonly SetPositionFlags[] PlacementFlags =
        {
            SetPositionFlags.Placement,
            SetPositionFlags.Teleport,
            SetPositionFlags.Restore,
            SetPositionFlags.Placement | SetPositionFlags.Slide,
            SetPositionFlags.Teleport | SetPositionFlags.Slide | SetPositionFlags.SendPositionEvent,
            SetPositionFlags.Teleport | SetPositionFlags.DontCreateCells,
            SetPositionFlags.Placement | SetPositionFlags.Scatter,
            SetPositionFlags.Teleport | SetPositionFlags.Scatter | SetPositionFlags.Slide,
            SetPositionFlags.Placement | SetPositionFlags.RandomScatter,
            SetPositionFlags.Teleport | SetPositionFlags.Line,
            SetPositionFlags.Placement | SetPositionFlags.Teleport | SetPositionFlags.Restore | SetPositionFlags.Slide | SetPositionFlags.DontCreateCells |
                SetPositionFlags.Scatter | SetPositionFlags.RandomScatter | SetPositionFlags.Line | SetPositionFlags.SendPositionEvent,
            0,
        };

        /// <summary>
        /// The setup and the motion table of creatures: a human, and a spread of the monsters of the world.
        /// </summary>
        private static readonly (uint Setup, uint MotionTable)[] Kinds =
        {
            (0x02000001, 0x09000001), (0x02001036, 0x09000148), (0x020010DD, 0x09000162), (0x02000AA9, 0x09000002),
            (0x02000A36, 0x090000BA), (0x02000AE1, 0x09000127), (0x02000F89, 0x0900007B), (0x02000F47, 0x09000028),
            (0x020004D6, 0x09000114), (0x02000CAC, 0x0900008F), (0x02000AAD, 0x090000BF),
        };

        private static readonly PhysicsState[] States =
        {
            PhysicsState.Gravity | PhysicsState.ReportCollisions,
            PhysicsState.Gravity | PhysicsState.ReportCollisions,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.Ethereal,
            PhysicsState.Gravity | PhysicsState.ReportCollisions,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide,
            PhysicsState.ReportCollisions,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.Static,
        };

        private static readonly float[] Scales = { 1.0f, 1.0f, 0.7f, 1.4f };

        private static readonly float[] Speeds = { 1.0f, 1.0f, 0.7f, 1.4f, 2.5f, 0.0f, -1.0f };

        private static readonly uint[] RunSkills = { 0, 0, 50, 150, 300 };

        private static readonly uint[] Keys =
        {
            (uint)MotionCommand.WalkForward, (uint)MotionCommand.WalkForward, (uint)MotionCommand.WalkBackwards, (uint)MotionCommand.RunForward,
            (uint)MotionCommand.TurnRight, (uint)MotionCommand.TurnLeft, (uint)MotionCommand.SideStepRight, (uint)MotionCommand.SideStepLeft,
            (uint)MotionCommand.Ready,
        };

        // The motions for which a server's world and a client's world give different answers to "can a jump begin", and the ones next to them
        private static readonly uint[] JumpKeys =
        {
            (uint)MotionCommand.Fallen, (uint)MotionCommand.Falling, (uint)MotionCommand.Sanctuary, (uint)MotionCommand.WoahDuplicate2,
            (uint)MotionCommand.DoubleThrustHigh, (uint)MotionCommand.TripleThrustLow, (uint)MotionCommand.TripleThrustHigh,
            (uint)MotionCommand.MagicPowerUp01Purple, (uint)MotionCommand.MagicPowerUp07Purple, (uint)MotionCommand.MagicPowerUp08Purple,
            (uint)MotionCommand.MagicPowerUp10Purple, (uint)MotionCommand.Helper,
        };

        private static readonly Dictionary<uint, uint> MotionsByNumber = MakeMotionsByNumber();

        private PhysicsWorld world;
        private double now;
        private double oldTimeBefore;
        private uint nextGuid;
        private uint nextPlayerGuid;
        private List<Actor> actors;
        private Dictionary<uint, MotionChoices> choices;
        private readonly Dictionary<string, int> calls = new Dictionary<string, int>();
        private readonly Dictionary<string, int> thrown = new Dictionary<string, int>();
        private readonly List<PhysicsObj> visible = new List<PhysicsObj>();
        private readonly List<KeyValuePair<PhysicsObj, double>> queued = new List<KeyValuePair<PhysicsObj, double>>();
        private readonly List<string> trail = new List<string>();
        private readonly Dictionary<string, int> placements = new Dictionary<string, int>();
        private bool placing;
        private bool staling;
        private int visibleCompared;
        private int visibleChecks;

        /// <summary>
        /// One creature in both worlds.
        /// </summary>
        private static readonly (OldObjectMaint.VisibleObjectType Old, VisibleObjectType New)[] VisibleTypes =
        {
            (OldObjectMaint.VisibleObjectType.Players, VisibleObjectType.Players),
            (OldObjectMaint.VisibleObjectType.AttackTargets, VisibleObjectType.AttackTargets),
        };

        private sealed class Actor
        {
            public Creature WorldObject;
            public List<string> OldEvents;
            public Role Role;

            /// <summary>
            /// Taken out of the world for good.
            /// </summary>
            public bool Destroyed;

            /// <summary>
            /// How many others listed it as a player they know when its host object was freed.
            /// </summary>
            public int ListedWhenFreed;
            public OldPhysicsObj Old;
            public PhysicsObj New;
            public RigWeenie Weenie;
            public string What;
            public MotionChoices Motions;
            public WorldPosition Home;
            public List<Actor> Others;

            /// <summary>
            /// The server's side is a Player. A creature of the role Player has a player's id and is none.
            /// </summary>
            public bool RealPlayer;

            /// <summary>
            /// A player whose physics the server steps: a player killer or a player killer lite.
            /// </summary>
            public bool FastTick;
            public double NextAt;
            public bool Gone;
            public int EventsCompared;

            /// <summary>
            /// When set, how long the creature is left alone after what it was last told.
            /// </summary>
            public double Patience;
        }

        /// <summary>
        /// The server's creature, which notes what its physics object tells it and does nothing else about it.
        /// </summary>
        private sealed class RigCreature : Creature
        {
            public readonly List<string> Events = new List<string>();

            public RigCreature(Weenie weenie, ObjectGuid guid) : base(weenie, guid)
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

            public override void HandleMotionDone(uint motionID, bool success)
            {
                Events.Add($"motion {motionID:X8} done {success}");
            }

            public override void OnMoveComplete(WeenieError status)
            {
                Events.Add($"move complete {status}");
            }
        }

        /// <summary>
        /// The server's combat pet, which notes the same things.
        /// </summary>
        private sealed class RigPet : CombatPet
        {
            public readonly List<string> Events = new List<string>();

            public RigPet(Weenie weenie, ObjectGuid guid) : base(weenie, guid)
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

            public override void HandleMotionDone(uint motionID, bool success)
            {
                Events.Add($"motion {motionID:X8} done {success}");
            }

            public override void OnMoveComplete(WeenieError status)
            {
                Events.Add($"move complete {status}");
            }
        }

        /// <summary>
        /// What a creature is to the tables of who sees whom and who may attack whom. A player is one by its id alone.
        /// </summary>
        private enum Role
        {
            Player,
            Monster,
            FactionMonster,
            FoeMonster,
            PkMonster,
            Pet,
            Bystander,
        }

        private static readonly Role[] Roles =
        {
            Role.Player, Role.Player, Role.Player, Role.Monster, Role.Monster, Role.Monster, Role.FactionMonster, Role.FactionMonster,
            Role.FoeMonster, Role.FoeMonster, Role.PkMonster, Role.Pet, Role.Pet, Role.Bystander,
        };

        private static readonly CreatureType[] CreatureTypes = { CreatureType.Olthoi, CreatureType.Banderling, CreatureType.Drudge };

        // What the server tells a player's client of: noted in place of the server's methods, which send it to the player's session.
        private static readonly List<string> OldTold = new List<string>();
        private static readonly List<string> NewTold = new List<string>();
        private static int toldCompared;
        private static int tableEntries;
        private static bool patched;

        private static void NoteWhatTheServerTells()
        {
            if (patched)
                return;

            var harmony = new Harmony("ace.tests.physics.library");

            harmony.Patch(typeof(OldPhysicsObj).GetMethod(nameof(OldPhysicsObj.enqueue_objs)),
                prefix: new HarmonyMethod(typeof(MovementTests).GetMethod(nameof(OldEnqueueObjs), BindingFlags.NonPublic | BindingFlags.Static)));

            harmony.Patch(typeof(OldPhysicsObj).GetMethod(nameof(OldPhysicsObj.enqueue_obj)),
                prefix: new HarmonyMethod(typeof(MovementTests).GetMethod(nameof(OldEnqueueObj), BindingFlags.NonPublic | BindingFlags.Static)));

            patched = true;
        }

        private static bool OldEnqueueObjs(OldPhysicsObj __instance, IEnumerable<OldPhysicsObj> newlyVisible)
        {
            var ids = newlyVisible.Select(o => o.ID.ToString("X8")).ToList();

            // the library does not tell of nothing
            if (ids.Count > 0)
                OldTold.Add($"{__instance.ID:X8} is told of {string.Join(" ", ids)}");

            return false;
        }

        private static bool OldEnqueueObj(OldPhysicsObj __instance, OldPhysicsObj newlyVisible)
        {
            OldTold.Add($"{__instance.ID:X8} is told of {newlyVisible.ID:X8}");

            return false;
        }

        /// <summary>
        /// The library's host object, which answers as the server's does for a creature that is no player, and notes the same things.
        /// </summary>
        private class RigWeenie : WeenieObject
        {
            public readonly List<string> Events = new List<string>();

            /// <summary>
            /// The cell the object was in when its host was last told of a change of cell.
            /// </summary>
            public uint CellTold;

            public int CellChanges;

            public PhysicsObj Obj;

            public bool Monster;
            public bool Pet;
            public FactionBits Faction;
            public CreatureType? Foe;
            public CreatureType? Kind;
            public PlayerKillerStatus Pk;
            public bool Teleporting;
            public bool Stale;

            public override bool IsTeleporting => Teleporting;

            public override bool IsStale => Stale;

            public override bool IsMonster => Monster;

            public override bool IsCombatPet => Pet;

            public override FactionBits Faction1Bits => Faction;

            public override CreatureType? FoeType => Foe;

            public override CreatureType? CreatureType => Stale ? null : Kind;

            public override PlayerKillerStatus PlayerKillerStatus => Pk;

            public override void OnObjectsVisible(List<PhysicsObj> objs)
            {
                NewTold.Add($"{id:X8} is told of {string.Join(" ", objs.Select(o => o.Id.ToString("X8")))}");
            }

            public override void OnObjectVisible(PhysicsObj obj)
            {
                NewTold.Add($"{id:X8} is told of {obj.Id:X8}");
            }

            private readonly uint id;
            private readonly uint runSkill;

            public RigWeenie(uint id, uint runSkill)
            {
                this.id = id;
                this.runSkill = runSkill;
            }

            public override void OnCellChanged()
            {
                CellTold = Obj.CurCell.Id;
                CellChanges++;
            }

            public override string Name => "rig";

            public override bool IsCreature => true;

            public override bool InqRunRate(ref float rate)
            {
                // the server reads the skill from its host object, and takes none when that is gone
                rate = (float)MovementSystem.GetRunRate(0.0f, Stale ? 0 : (int)runSkill, 1.0f);

                return true;
            }

            public override void DoCollision(in ObjCollisionProfile profile, PhysicsObj target)
            {
                Hit(target);
            }

            public override void DoCollision(in AtkCollisionProfile profile, PhysicsObj target)
            {
                Hit(target);
            }

            private void Hit(PhysicsObj target)
            {
                // the server's host object drops a collision of an object with itself
                if (target.Id != id)
                    Events.Add($"hit {target.Id:X8}");
            }

            public override void DoCollision(EnvCollisionProfile profile)
            {
                Events.Add("hit the environment");
            }

            public override void OnMotionDone(uint motion, bool success)
            {
                Events.Add($"motion {motion:X8} done {success}");
            }

            public override void OnMoveComplete(WeenieError status)
            {
                Events.Add($"move complete {status}");
            }
        }

        /// <summary>
        /// The motions a motion table knows, to choose from.
        /// </summary>
        private sealed class MotionChoices
        {
            public readonly uint[] Styles;
            public readonly uint[] Any;

            /// <summary>
            /// Whether the table has two motions that are a substate and a modifier at once, each with a cycle that starts from any substate.
            /// The server's physics, and the library with it, can take turns between two such motions until the stack is used up.
            /// </summary>
            public readonly bool CanTakeTurnsForever;

            private readonly Dictionary<uint, uint[]> cyclesByStyle = new Dictionary<uint, uint[]>();

            public MotionChoices(DatLoader.FileTypes.MotionTable dat)
            {
                Styles = dat.StyleDefaults.Keys.OrderBy(k => k).DefaultIfEmpty(0x8000003Du).ToArray();

                var all = new SortedSet<uint> { (uint)MotionCommand.Ready, (uint)MotionCommand.Jump, (uint)MotionCommand.Dead, (uint)MotionCommand.Sleeping, 0x10000050 };

                all.UnionWith(dat.StyleDefaults.Values);
                all.UnionWith(dat.Cycles.Keys.Select(k => Whole(k, CommandMask.SubState)));
                all.UnionWith(dat.Modifiers.Keys.Select(k => Whole(k, CommandMask.Modifier)));
                all.UnionWith(dat.Links.Values.SelectMany(l => l.Keys));

                Any = all.ToArray();

                foreach (var group in dat.Cycles.Keys.GroupBy(k => k >> 16))
                    cyclesByStyle[group.Key] = group.Select(k => Whole(k, CommandMask.SubState)).OrderBy(k => k).ToArray();

                var switching = 0;

                foreach (var motion in Any)
                {
                    if ((motion & (uint)CommandMask.SubState) == 0 || (motion & (uint)CommandMask.Modifier) == 0)
                        continue;

                    if (dat.Cycles.Any(c => (c.Key & 0xFFFF) == (motion & 0xFFFF) && (c.Value.Bitfield & 2) == 0))
                        switching++;
                }

                CanTakeTurnsForever = switching >= 2;
            }

            public uint CycleOf(Inputs inputs, uint style)
            {
                if (cyclesByStyle.TryGetValue(style & 0xFFFF, out var cycles))
                    return cycles[inputs.Int(cycles.Length)];

                return Any[inputs.Int(Any.Length)];
            }

            private static uint Whole(uint key, CommandMask kind)
            {
                return MotionsByNumber.TryGetValue(key & 0xFFFF, out var motion) ? motion : (uint)kind | (key & 0xFFFF);
            }
        }

        private static Dictionary<uint, uint> MakeMotionsByNumber()
        {
            var motions = new Dictionary<uint, uint>();

            foreach (var motion in Enum.GetValues<MotionCommand>())
                motions.TryAdd((uint)motion & 0xFFFF, (uint)motion);

            return motions;
        }

        [TestInitialize]
        public void SetUp()
        {
            world = Worlds.Require();

            oldTimeBefore = Timers.PortalYearTicks;

            // a fixed start, so that every run sees the same times
            now = 600_000_000.0;
            SetTime();

            nextGuid = 0x80010100;
            nextPlayerGuid = 0x50000100;

            NoteWhatTheServerTells();

            OldTold.Clear();
            NewTold.Clear();
            toldCompared = 0;
            tableEntries = 0;
            actors = new List<Actor>();
            choices = new Dictionary<uint, MotionChoices>();
        }

        [TestCleanup]
        public void TearDown()
        {
            if (actors != null)
            {
                foreach (var actor in actors)
                {
                    if (actor.Old != null)
                        actor.Old.DestroyObject();

                    if (actor.New != null)
                        actor.New.DestroyObject();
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
        public void CreaturesIndoors_MoveAsTheServers()
        {
            var inputs = new Inputs(51);
            var kinds = ChooseKinds();

            foreach (var sample in Worlds.Samples().Where(s => s.Buildings == 0 && s.Cells > 100).OrderByDescending(s => s.Cells).Take(3))
            {
                var stride = Math.Max(1, sample.Cells / 45);

                for (var i = 0; i < sample.Cells; i += stride)
                {
                    var cell = world.GetLandCell((sample.Id & 0xFFFF0000) | (uint)(0x100 + i)) as EnvCell;

                    if (cell == null || cell.CellStructure == null)
                        continue;

                    var middle = cell.Pos.Frame.LocalToGlobal(cell.CellStructure.PhysicsBsp.GetSphere().Center);

                    Place(new Position(cell.Id, middle.X, middle.Y, middle.Z, 0, 0, 0, 1), inputs, kinds);
                }
            }

            RunAll(inputs, seconds: 60.0);
        }

        [TestMethod]
        public void CreaturesOutdoors_MoveAsTheServers()
        {
            var inputs = new Inputs(52);
            var kinds = ChooseKinds();

            foreach (var sample in Worlds.Samples().OrderByDescending(s => s.Buildings).Take(3))
            {
                var landblock = world.GetLandblock(sample.Id);

                // near one another, so that they meet
                var corner = new Vector3(inputs.Plain(20.0f, 110.0f), inputs.Plain(20.0f, 110.0f), 0);

                for (var i = 0; i < 70; i++)
                {
                    var point = corner + new Vector3(inputs.Plain(0.0f, 60.0f), inputs.Plain(0.0f, 60.0f), 0);

                    point.Z = landblock.GetZ(point) + inputs.Plain(0.05f, 1.0f);

                    var cellId = LandDefs.GetOutdoorCell(sample.Id, point);
                    var heading = inputs.Upright();

                    Place(new Position(cellId, point.X, point.Y, point.Z, heading.X, heading.Y, heading.Z, heading.W), inputs, kinds);
                }
            }

            RunAll(inputs, seconds: 60.0);
        }

        [TestMethod]
        public void CreaturesInAndAroundBuildings_MoveAsTheServers()
        {
            var inputs = new Inputs(53);
            var kinds = ChooseKinds();

            PlaceInAndAroundBuildings(inputs, kinds);

            RunAll(inputs, seconds: 30.0);
        }

        /// <summary>
        /// The creatures are also put somewhere by their hosts, one decision in three: at a place with each choice a placement has, scattered
        /// around a place, and moved as the server moves a player to where its client says it is. And one is made the watcher of another directly.
        /// </summary>
        [TestMethod]
        public void CreaturesThatArePut_AreWhereTheServersAre()
        {
            var inputs = new Inputs(54);
            var kinds = ChooseKinds();

            placing = true;

            PlaceInAndAroundBuildings(inputs, kinds);

            try
            {
                RunAll(inputs, seconds: 30.0);
            }
            finally
            {
                ((ThreadLocal<Random>)RandomOfThread.GetValue(null)).Value = new Random();
            }

            Console.WriteLine("placements: " + string.Join(", ", placements.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}")));

            foreach (var name in new[] { "SetPosition", "SetPosition scattered", "UpdateObjectServer", "UpdateObjectServerNew", "add_voyeur" })
                Assert.IsGreaterThan(40, calls.GetValueOrDefault(name), name + " was seldom called");

            Assert.IsGreaterThan(20, placements.GetValueOrDefault("SetPosition OK"));
            Assert.IsGreaterThan(20, placements.Where(p => p.Key.StartsWith("SetPosition ", StringComparison.Ordinal) && !p.Key.EndsWith(" OK", StringComparison.Ordinal)).Sum(p => p.Value));
            Assert.IsGreaterThan(10, placements.GetValueOrDefault("scattered to another place"));
            Assert.IsGreaterThan(5, placements.GetValueOrDefault("UpdateObjectServer teleporting"));
            Assert.IsGreaterThan(5, placements.GetValueOrDefault("UpdateObjectServerNew teleporting"));
            Assert.IsGreaterThan(0, placements.GetValueOrDefault("UpdateObjectServer False") + placements.GetValueOrDefault("UpdateObjectServerNew False"));

            foreach (var name in new[] { "on the edge of a landblock", "two landblocks away", "a late update", "frozen" })
                Assert.IsGreaterThan(3, placements.GetValueOrDefault(name), name + " was seldom tried");
        }

        /// <summary>
        /// A creature that is destroyed stays on the lists of the monsters that were given it without its knowing. When the server has freed
        /// its host object, each of them drops it the next time it looks around.
        /// </summary>
        [TestMethod]
        public void CreaturesThatNoLongerExist_AreDroppedAsTheServerDropsThem()
        {
            var inputs = new Inputs(55);
            var kinds = ChooseKinds();

            staling = true;

            PlaceInAndAroundBuildings(inputs, kinds);

            RunAll(inputs, seconds: 30.0);

            var freed = actors.Where(a => a.Weenie.Stale).ToList();
            var listedWhenFreed = freed.Sum(a => a.ListedWhenFreed);
            var listedStill = freed.Sum(a => actors.Count(other => other != a && ListsAsPlayer(other, a.New)));

            Console.WriteLine($"{freed.Count} creatures no longer exist ({freed.Count(a => a.New.IsPlayer)} players): on {listedWhenFreed} lists of known players when freed, on {listedStill} at the end");

            Assert.IsGreaterThan(3, freed.Count(a => a.New.IsPlayer));
            Assert.IsGreaterThan(10, listedWhenFreed);
            Assert.IsLessThan(listedWhenFreed, listedStill);
        }

        /// <summary>
        /// A watcher keeps the context it gave when its target tells of itself, as in retail's TargetManager::ReceiveUpdate. The server's
        /// physics takes the update's, which is always 0. Every watch of a server is started with 0, so the scenes give no other.
        /// </summary>
        [TestMethod]
        public void AWatcher_KeepsItsContextWhenItsTargetTellsOfItself()
        {
            var ownWorld = new PhysicsWorld(DatFiles.Require()) { CurrentTime = 800_000_000.0 };

            var target = new PhysicsObj(ownWorld);
            target.SetObjectId(0x80200001);

            var watcher = new PhysicsObj(ownWorld);
            watcher.SetObjectId(0x80200002);

            watcher.SetTarget(3, target.Id, 0.5f, 0.0);

            var info = watcher.TargetManager.TargetInfo;

            // the target told of itself at once
            Assert.AreEqual(TargetStatus.OK, info.Status);
            Assert.AreEqual(target.Id, info.ObjectId);
            Assert.AreEqual(3u, info.ContextId);
        }

        private static bool ListsAsPlayer(Actor actor, PhysicsObj player)
        {
            foreach (var known in actor.New.ObjMaint.GetKnownPlayers())
            {
                if (ReferenceEquals(known, player))
                    return true;
            }

            return false;
        }

        private void PlaceInAndAroundBuildings(Inputs inputs, List<(uint Setup, uint MotionTable)> kinds)
        {
            var rooms = 0;
            var roomsThatLookOut = 0;

            foreach (var sample in Worlds.Samples().Where(s => s.Buildings > 0).OrderByDescending(s => s.Buildings).Take(3))
            {
                var landblock = world.GetLandblock(sample.Id);
                var stride = Math.Max(1, sample.Cells / 25);
                Vector3? door = null;

                // in the rooms
                for (var i = 0; i < sample.Cells; i += stride)
                {
                    var cell = world.GetLandCell((sample.Id & 0xFFFF0000) | (uint)(0x100 + i)) as EnvCell;

                    if (cell == null || cell.CellStructure == null)
                        continue;

                    var middle = cell.Pos.Frame.LocalToGlobal(cell.CellStructure.PhysicsBsp.GetSphere().Center);

                    Place(new Position(cell.Id, middle.X, middle.Y, middle.Z, 0, 0, 0, 1), inputs, kinds);

                    rooms++;

                    if (cell.SeenOutside)
                    {
                        roomsThatLookOut++;
                        door ??= middle;
                    }
                }

                // and outside, near a room that looks out
                var near = door ?? new Vector3(96.0f, 96.0f, 0);

                for (var i = 0; i < 25; i++)
                {
                    var point = new Vector3(
                        Math.Clamp(near.X + inputs.Plain(-25.0f, 25.0f), 5.0f, 187.0f),
                        Math.Clamp(near.Y + inputs.Plain(-25.0f, 25.0f), 5.0f, 187.0f),
                        0);

                    point.Z = landblock.GetZ(point) + inputs.Plain(0.05f, 1.0f);

                    var cellId = LandDefs.GetOutdoorCell(sample.Id, point);
                    var heading = inputs.Upright();

                    Place(new Position(cellId, point.X, point.Y, point.Z, heading.X, heading.Y, heading.Z, heading.W), inputs, kinds);
                }
            }

            Console.WriteLine($"{rooms} rooms tried, {roomsThatLookOut} of them look out");

            Assert.IsGreaterThan(5, roomsThatLookOut);
            Assert.IsGreaterThan(5, rooms - roomsThatLookOut);
        }

        /// <summary>
        /// The kinds whose setup and motion table the dat files have, without the ones the server's physics could not be trusted to return from.
        /// </summary>
        private List<(uint Setup, uint MotionTable)> ChooseKinds()
        {
            var data = world.Data;
            var kinds = new List<(uint Setup, uint MotionTable)>();

            foreach (var kind in Kinds)
            {
                if (!data.PortalDat.AllFiles.ContainsKey(kind.Setup) || !data.PortalDat.AllFiles.ContainsKey(kind.MotionTable))
                    continue;

                var motions = new MotionChoices(data.PortalDat.ReadFromDat<DatLoader.FileTypes.MotionTable>(kind.MotionTable));

                if (motions.CanTakeTurnsForever)
                {
                    Console.WriteLine($"motion table {kind.MotionTable:X8} is left out: two of its motions can take turns until the stack is used up");
                    continue;
                }

                choices[kind.MotionTable] = motions;
                kinds.Add(kind);
            }

            // for a creature without a motion table: the motions that every creature is asked for
            choices[0] = new MotionChoices(new DatLoader.FileTypes.MotionTable());

            Console.WriteLine($"{kinds.Count} kinds of creature");

            Assert.IsGreaterThan(5, kinds.Count);

            return kinds;
        }

        private void Place(Position location, Inputs inputs, List<(uint Setup, uint MotionTable)> kinds)
        {
            var role = Roles[inputs.Int(Roles.Length)];
            var guid = role == Role.Player ? nextPlayerGuid++ : nextGuid++;
            var kind = kinds[inputs.Int(kinds.Count)];
            var state = States[inputs.Int(States.Length)];
            var scale = Scales[inputs.Int(Scales.Length)];
            var runSkill = RunSkills[inputs.Int(RunSkills.Length)];

            // one in eight has no motion table: it gets its movement manager when it is first told to move
            if (inputs.Chance(8))
                kind.MotionTable = 0;

            var weenie = new Weenie
            {
                WeenieClassId = 1,
                ClassName = "rig",
                WeenieType = WeenieType.Creature,
                PropertiesDID = new Dictionary<PropertyDataId, uint> { [PropertyDataId.Setup] = kind.Setup },
                PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.PhysicsState] = (int)state, [PropertyInt.ItemType] = (int)ItemType.Creature },
                PropertiesFloat = new Dictionary<PropertyFloat, double> { [PropertyFloat.DefaultScale] = scale },
                PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "rig" },
                PropertiesBool = new Dictionary<PropertyBool, bool>(),
                PropertiesSkill = new Dictionary<Skill, PropertiesSkill> { [Skill.Run] = new PropertiesSkill { InitLevel = runSkill, SAC = SkillAdvancementClass.Trained } },
                PropertiesAttribute = new Dictionary<PropertyAttribute, PropertiesAttribute>(),
                PropertiesAttribute2nd = new Dictionary<PropertyAttribute2nd, PropertiesAttribute2nd>(),
            };

            if (kind.MotionTable != 0)
                weenie.PropertiesDID[PropertyDataId.MotionTable] = kind.MotionTable;

            weenie.PropertiesInt[PropertyInt.CreatureType] = (int)CreatureTypes[inputs.Int(CreatureTypes.Length)];

            if (role == Role.FactionMonster)
                weenie.PropertiesInt[PropertyInt.Faction1Bits] = (int)(inputs.Chance(2) ? FactionBits.CelestialHand : FactionBits.EldrytchWeb);

            if (role == Role.FoeMonster)
                weenie.PropertiesInt[PropertyInt.FoeType] = (int)CreatureTypes[inputs.Int(CreatureTypes.Length)];

            if (role == Role.PkMonster)
                weenie.PropertiesInt[PropertyInt.PlayerKillerStatus] = (int)PlayerKillerStatus.PK;

            var actor = new Actor { Role = role, What = $"{role} {guid:X8} of setup {kind.Setup:X8} and motion table {kind.MotionTable:X8}", Motions = choices[kind.MotionTable] };

            // the server: as Landblock.AddWorldObjectInternal does
            Creature wo;

            if (role == Role.Pet)
            {
                var pet = new RigPet(weenie, new ObjectGuid(guid));

                actor.OldEvents = pet.Events;
                wo = pet;
            }
            else
            {
                var creature = new RigCreature(weenie, new ObjectGuid(guid));

                actor.OldEvents = creature.Events;
                wo = creature;
            }

            // the server's host object reads what the creature is when the physics object is made
            wo.IsMonster = role == Role.Monster || role == Role.FactionMonster || role == Role.FoeMonster || role == Role.PkMonster;

            WorldObject.AdjustDungeon(location);

            wo.Location = new Position(location);
            wo.InitPhysicsObj();

            var old = wo.PhysicsObj;

            // the library: the calls of WorldObject.InitPhysicsObj for a creature
            var obj = new PhysicsObj(world);

            actor.Weenie = new RigWeenie(guid, wo.GetCreatureSkill(Skill.Run).Current)
            {
                Monster = old.WeenieObj.IsMonster,
                Pet = old.WeenieObj.IsCombatPet,
                Faction = old.WeenieObj.Faction1Bits,
                Foe = old.WeenieObj.FoeType,
                Kind = wo.CreatureType,
                Pk = old.WeenieObj.PlayerKillerStatus,
            };

            SameBits.Assert(role == Role.Player, old.IsPlayer, actor.What + " is a player to the server's physics");
            SameBits.Assert(wo.IsMonster, old.WeenieObj.IsMonster, actor.What + " is a monster to the server's physics");
            SameBits.Assert(role == Role.Pet, old.WeenieObj.IsCombatPet, actor.What + " is a combat pet to the server's physics");

            actor.Weenie.Obj = obj;

            obj.MakeAnimObject(kind.Setup, true);
            obj.SetObjectId(guid);
            obj.SetWeenieObj(actor.Weenie);
            obj.SetMotionTableId(kind.MotionTable);
            obj.SetScaleStatic(scale);
            obj.State = old.State;

            SameObjects.Assert(old, obj, actor.What + " when made");
            SameMovement.Assert(old, obj, actor.What + " when made");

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

            SameBits.Assert(oldPlaced, placed, actor.What + " found a place");

            if (!placed)
                return;

            actor.WorldObject = wo;
            actor.Old = wo.PhysicsObj;
            actor.New = obj;

            AssertSame(actor, "when placed");

            actors.Add(actor);
        }

        private void RunAll(Inputs inputs, double seconds)
        {
            Console.WriteLine($"{actors.Count} creatures found a place");

            Assert.IsGreaterThan(60, actors.Count);

            foreach (var group in actors.GroupBy(a => a.New.Position.Cell >> 16))
            {
                var others = group.ToList();

                foreach (var actor in others)
                    actor.Others = others;
            }

            // the landblocks around a landblock are the ones its host names: here, the others of the test
            var landblockIds = actors.Select(a => a.New.Position.Cell | 0xFFFF).Distinct().ToList();

            foreach (var id in landblockIds)
            {
                world.GetLandblock(id).SetAdjacents(landblockIds.Where(other => other != id).Select(other => world.GetLandblock(other)));

                OldAdjacents.SetValue(Worlds.OldLandblock(id), landblockIds.Where(other => other != id).Select(other => Worlds.OldLandblock(other)).ToList());
            }

            // A creature may walk off its landblock. The server names the landblocks around a landblock when it loads it, which the
            // library leaves to its host: the ones around are loaded now, and named on both sides as the server names them.
            var around = new List<uint>();

            foreach (var id in landblockIds)
            {
                var x = (int)(id >> 24);
                var y = (int)(id >> 16) & 0xFF;

                for (var dx = -1; dx <= 1; dx++)
                {
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        var nx = x + dx;
                        var ny = y + dy;

                        if (nx < 0 || nx > 254 || ny < 0 || ny > 254)
                            continue;

                        var neighbour = ((uint)nx << 24) | ((uint)ny << 16) | 0xFFFF;

                        if (!landblockIds.Contains(neighbour) && !around.Contains(neighbour))
                            around.Add(neighbour);
                    }
                }
            }

            foreach (var id in around)
                Worlds.OldLandblock(id);

            foreach (var id in around)
                world.GetLandblock(id).SetAdjacents((Worlds.OldLandblock(id).get_adjacents() ?? new List<OldLandblock>()).Select(landblock => world.GetLandblock(landblock.ID)));

            int updates;

            try
            {
                // everything comes to rest on the floor
                updates = Simulate(2.0, inputs, decide: false);

                foreach (var actor in actors)
                    actor.Home = actor.New.Position;

                updates += Simulate(seconds, inputs, decide: true);

                // and what was begun comes to its end
                updates += Simulate(6.0, inputs, decide: false);
            }
            catch (AssertFailedException)
            {
                Console.WriteLine("the last calls: " + string.Join("; ", trail));
                throw;
            }

            QueueRules();

            var events = actors.SelectMany(a => a.Weenie.Events).ToList();
            var motionsDone = events.Count(e => e.StartsWith("motion", StringComparison.Ordinal));
            var movesDone = events.Where(e => e.StartsWith("move complete", StringComparison.Ordinal)).GroupBy(e => e).OrderByDescending(g => g.Count()).ToList();

            Console.WriteLine($"{updates} updates that ran, {actors.Sum(a => a.Weenie.CellChanges)} changes of cell, {visibleCompared} objects seen from a cell compared");

            Assert.IsGreaterThan(1000, visibleCompared);

            Console.WriteLine("roles: " + string.Join(", ", actors.GroupBy(a => a.Role).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}")) + $", {actors.Count(a => a.Destroyed)} destroyed");
            Console.WriteLine($"{tableEntries} table entries compared, {NewTold.Count} times a client was told of objects");

            if (!players)
                Assert.AreEqual(Enum.GetValues<Role>().Length, actors.Select(a => a.Role).Distinct().Count(), "a role is missing");

            Assert.IsGreaterThan(100_000, tableEntries);
            Assert.IsGreaterThan(5, NewTold.Count);
            Console.WriteLine("calls: " + string.Join(", ", calls.OrderBy(c => c.Key).Select(c => $"{c.Key} {c.Value}")));
            Console.WriteLine("calls that threw on both sides: " + (thrown.Count == 0 ? "none" : string.Join(", ", thrown.OrderBy(c => c.Key).Select(c => $"{c.Key} {c.Value}"))));
            Console.WriteLine($"{events.Count} things told to the hosts: {motionsDone} motions done, {events.Count(e => e.StartsWith("hit", StringComparison.Ordinal))} collisions");
            Console.WriteLine("moves: " + string.Join(", ", movesDone.Select(g => $"{g.Key} {g.Count()}")));

            Assert.IsGreaterThan(10_000, updates);
            Assert.IsGreaterThan(100, motionsDone);
            Assert.IsTrue(movesDone.Any(g => g.Key == "move complete None"), "no move came to its end");
        }

        /// <summary>
        /// Two rules of the list of the objects to be forgotten that the walk seldom meets: an object put on the list again keeps its time,
        /// and one whose time has come stays on the list until the list is gone through.
        /// </summary>
        private void QueueRules()
        {
            var tried = 0;

            foreach (var actor in actors)
            {
                var other = actor.Others.FirstOrDefault(a => a != actor && !a.Destroyed);

                if (actor.Destroyed || other == null || tried == 10)
                    continue;

                var old = actor.Old;
                var obj = actor.New;
                var again = true;
                var taken = true;

                Both(actor, "AddObjectToBeDestroyed", () => SameBits.Assert(old.ObjMaint.AddObjectToBeDestroyed(other.Old), obj.ObjMaint.AddObjectToBeDestroyed(other.New), actor.What + " add object to be destroyed"), () => { });

                now += 5.0;
                SetTime();

                Both(actor, "AddObjectToBeDestroyed", () => SameBits.Assert(old.ObjMaint.AddObjectToBeDestroyed(other.Old), again = obj.ObjMaint.AddObjectToBeDestroyed(other.New), actor.What + " add object to be destroyed again"), () => { });

                Assert.IsFalse(again, actor.What + ": an object on the list was put on it again");

                now += 30.0;
                SetTime();

                Both(actor, "RemoveObjectToBeDestroyed", () => SameBits.Assert(old.ObjMaint.RemoveObjectToBeDestroyed(other.Old), taken = obj.ObjMaint.RemoveObjectToBeDestroyed(other.New), actor.What + " remove object whose time has come"), () => { });

                Assert.IsFalse(taken, actor.What + ": an object whose time had come was taken off the list");

                Both(actor, "DestroyObjects", () => SameBits.Assert(old.ObjMaint.DestroyObjects().Count, obj.ObjMaint.DestroyObjects(), actor.What + " objects forgotten"), () => { });

                tried++;
            }

            Assert.AreEqual(10, tried, "the rules of the list were not tried");
        }

        /// <summary>
        /// The clock runs. Each creature is told something now and then, and all are updated as the server updates a creature.
        /// </summary>
        /// <returns>How many updates did something.</returns>
        private int Simulate(double seconds, Inputs inputs, bool decide)
        {
            var ran = 0;
            var steps = (int)(seconds / Tick);

            for (var step = 0; step < steps; step++)
            {
                now += Tick;
                SetTime();

                if (decide)
                {
                    foreach (var actor in actors)
                    {
                        if (now < actor.NextAt)
                            continue;

                        actor.Patience = 0;

                        if (actor.RealPlayer)
                            DecideAsAPlayer(actor, inputs);
                        else
                            Decide(actor, inputs);

                        actor.NextAt = now + (actor.Patience > 0 ? actor.Patience : inputs.Plain(0.05f, 2.5f));
                    }
                }

                foreach (var actor in actors)
                {
                    var expected = OldDue(actor) && actor.Old.update_object();
                    var actual = NewDue(actor) && actor.New.UpdateObject();

                    SameBits.Assert(expected, actual, $"{actor.What} update at {now:R} ran");
                    SameBits.Assert(actor.Old.UpdateTime, actor.New.UpdateTime, $"{actor.What} update time at {now:R}");

                    AssertSame(actor, $"after the update at {now:R}");

                    if (actual)
                        ran++;
                }

                // an update can change another creature too: the one it watches, the one it runs into
                if (step % 10 == 9)
                {
                    foreach (var actor in actors)
                    {
                        // as the server for a player on every tick
                        if (actor.New.IsPlayer && !actor.Destroyed)
                            SameBits.Assert(actor.Old.ObjMaint.DestroyObjects().Count, actor.New.ObjMaint.DestroyObjects(), $"{actor.What} objects forgotten at {now:R}");

                        AssertSame(actor, $"at {now:R}");
                        AssertSameAnswers(actor, $"at {now:R}");
                        AssertSameVisible(actor, $"at {now:R}");
                    }
                }
            }

            return ran;
        }

        private static void AssertSame(Actor actor, string when)
        {
            var what = $"{actor.What} {when}";

            SameObjects.Assert(actor.Old, actor.New, what);
            SameMovement.Assert(actor.Old, actor.New, what);

            tableEntries += SameVisibility.Assert(actor.Old, actor.New, what);

            // what the players' clients are told of, by any object's move
            SameBits.Assert(OldTold.Count, NewTold.Count, $"{what}: how much the clients were told (the server's last: {OldTold.LastOrDefault()}, the library's last: {NewTold.LastOrDefault()})");

            for (; toldCompared < NewTold.Count; toldCompared++)
                SameBits.Assert(OldTold[toldCompared], NewTold[toldCompared], $"{what}: what a client was told");

            var expected = actor.OldEvents;
            var actual = actor.Weenie.Events;

            for (var i = actor.EventsCompared; i < Math.Min(expected.Count, actual.Count); i++)
                SameBits.Assert(expected[i], actual[i], $"{what}: what its host was told ({i})");

            SameBits.Assert(expected.Count, actual.Count, $"{what}: how much its host was told (the server's last: {expected.LastOrDefault()}, the library's last: {actual.LastOrDefault()})");

            actor.EventsCompared = actual.Count;

            // the host has been told of every change of cell
            if (actor.New.CurCell != null)
                SameBits.Assert(actor.New.CurCell.Id, actor.Weenie.CellTold, $"{what}: the cell its host was last told of");
        }

        /// <summary>
        /// The objects that can be seen from where the creature is: the ones a server tells a player's client about.
        /// </summary>
        private void AssertSameVisible(Actor actor, string when)
        {
            if (actor.New.CurCell == null)
                return;

            // the server names the landblocks around each landblock again whenever it loads one: the library's host does the same
            var around = actor.Old.CurLandblock?.get_adjacents();

            if (around != null && actor.New.CurLandblock != null)
                actor.New.CurLandblock.SetAdjacents(around.Select(landblock => world.GetLandblock(landblock.ID)));

            var expected = actor.Old.ObjMaint.GetVisibleObjects(actor.Old.CurCell);

            visible.Clear();
            actor.New.GetVisibleObjects(actor.New.CurCell, visible);

            SameBits.Assert(string.Join(" ", expected.Select(o => o.ID.ToString("X8"))), string.Join(" ", visible.Select(o => o.Id.ToString("X8"))), $"{actor.What} {when}: the objects seen from its cell");

            visibleCompared += visible.Count;

            // now and then, also what the server asks for a creature that is no player: the players, and the ones it may attack
            if (++visibleChecks % 4 != 0)
                return;

            foreach (var (oldType, type) in VisibleTypes)
            {
                expected = actor.Old.ObjMaint.GetVisibleObjects(actor.Old.CurCell, oldType);

                visible.Clear();
                actor.New.GetVisibleObjects(actor.New.CurCell, visible, type);

                SameBits.Assert(string.Join(" ", expected.Select(o => o.ID.ToString("X8"))), string.Join(" ", visible.Select(o => o.Id.ToString("X8"))), $"{actor.What} {when}: the {type} seen from its cell");

                expected = actor.Old.ObjMaint.GetVisibleObjectsDist(actor.Old.CurCell, oldType);

                visible.Clear();
                actor.New.GetVisibleObjectsDist(actor.New.CurCell, visible, type);

                SameBits.Assert(string.Join(" ", expected.Select(o => o.ID.ToString("X8"))), string.Join(" ", visible.Select(o => o.Id.ToString("X8"))), $"{actor.What} {when}: the {type} seen from its cell and near");

                visibleCompared += visible.Count;
            }
        }

        /// <summary>
        /// What the object and its motion interpreter answer when asked, which changes nothing.
        /// </summary>
        private static void AssertSameAnswers(Actor actor, string when)
        {
            var what = $"{actor.What} {when}";
            var old = actor.Old;
            var obj = actor.New;

            SameBits.Assert(old.IsMovingTo(), obj.IsMovingTo(), what + " is moving to");
            SameBits.Assert(old.IsSticky, obj.IsSticky, what + " is sticky");
            SameBits.Assert(old.get_sticky_object(), obj.GetStickyObject(), what + " sticky object");
            SameBits.Assert(old.IsFullyConstrained(), obj.IsFullyConstrained(), what + " is fully constrained");
            SameBits.Assert(old.motions_pending(), obj.MotionsPending(), what + " motions pending");
            SameBits.Assert(old.get_target_quantum(), obj.GetTargetQuantum(), what + " target quantum");
            SameBits.Assert(old.IsGrounded, obj.IsGrounded, what + " is grounded");

            if (obj.MovementManager == null)
                return;

            SameBits.Assert(old.IsMovingOrAnimating, obj.IsMovingOrAnimating, what + " is moving or animating");

            var oldInterp = old.MovementManager.MotionInterpreter;
            var interp = obj.MovementManager.MotionInterpreter;

            SameBits.Assert(oldInterp.get_max_speed(), interp.GetMaxSpeed(), what + " max speed");
            SameBits.Assert(oldInterp.get_adjusted_max_speed(), interp.GetAdjustedMaxSpeed(), what + " adjusted max speed");
            SameBits.Assert(oldInterp.get_state_velocity(), interp.GetStateVelocity(), what + " state velocity");
            SameBits.Assert(oldInterp.get_leave_ground_velocity(), interp.GetLeaveGroundVelocity(), what + " leave ground velocity");
            SameBits.Assert(oldInterp.get_jump_v_z(), interp.GetJumpVelocityZ(), what + " jump velocity");
            SameBits.Assert(oldInterp.is_standing_still(), interp.IsStandingStill(), what + " is standing still");
            SameBits.Assert(oldInterp.motions_pending(), interp.MotionsPending(), what + " interpreter motions pending");
            SameBits.Assert((uint)oldInterp.jump_charge_is_allowed(), (uint)interp.JumpChargeIsAllowed(), what + " jump charge is allowed");

            // With one motion pending the two differ: the library asks that motion as the retail client does, ACE.Server's physics only
            // from two on. No server code asks whether a jump is allowed.
            if (interp.PendingMotions.Count != 1)
                SameBits.Assert((uint)oldInterp.jump_is_allowed(0.5f, 10), (uint)interp.JumpIsAllowed(0.5f, 10), what + " jump is allowed");

            foreach (var key in Keys)
            {
                SameBits.Assert(oldInterp.contact_allows_move(key), interp.ContactAllowsMove(key), $"{what} contact allows {key:X8}");
                SameBits.Assert((uint)oldInterp.motion_allows_jump(key), (uint)interp.MotionAllowsJump(key), $"{what} motion {key:X8} allows a jump");
            }

            foreach (var key in JumpKeys)
                SameBits.Assert((uint)oldInterp.motion_allows_jump(key), (uint)interp.MotionAllowsJump(key), $"{what} motion {key:X8} allows a jump");
        }

        /// <summary>
        /// Makes the same call on both sides. A call that throws on one side has to throw the same on the other.
        /// </summary>
        private void Both(Actor actor, string name, Action oldCall, Action newCall)
        {
            Exception expected = null;
            Exception actual = null;

            try
            {
                oldCall();
            }
            catch (Exception ex) when (ex is not AssertFailedException)
            {
                expected = ex;
            }

            try
            {
                newCall();
            }
            catch (Exception ex) when (ex is not AssertFailedException)
            {
                actual = ex;
            }

            var what = $"{actor.What} {name} at {now:R}";

            SameBits.Assert(expected == null ? "returned" : expected.GetType().Name, actual == null ? "returned" : actual.GetType().Name,
                $"{what} (the server's: {expected?.Message} {FirstFrame(expected)}, the library's: {actual?.Message} {FirstFrame(actual)})");

            calls[name] = calls.GetValueOrDefault(name) + 1;

            // what led to a difference, should one show
            if (trail.Count == 80)
                trail.RemoveRange(0, 40);

            trail.Add($"{now:F3} {actor.New.Id:X8} {name}");

            if (expected != null)
                thrown[name] = thrown.GetValueOrDefault(name) + 1;

            AssertSame(actor, $"after {name} at {now:R}");
            AssertSameAnswers(actor, $"after {name} at {now:R}");
        }

        private static string FirstFrame(Exception ex)
        {
            return ex?.StackTrace?.Split('\n').FirstOrDefault()?.Trim();
        }

        /// <summary>
        /// The server's game code sets the time of the last update of an object that was at rest, before it tells it to move.
        /// </summary>
        private void WakeUp(Actor actor)
        {
            Both(actor, "wake up",
                () =>
                {
                    if (!actor.Old.IsMovingOrAnimating)
                        actor.Old.UpdateTime = now;
                },
                () =>
                {
                    if (!actor.New.IsMovingOrAnimating)
                        actor.New.UpdateTime = now;
                });
        }

        private static OldMovementParameters Old(MovementParameters p)
        {
            return new OldMovementParameters
            {
                Flags = (OldMovementParamFlags)(uint)p.Flags,
                DistanceToObject = p.DistanceToObject,
                MinDistance = p.MinDistance,
                DesiredHeading = p.DesiredHeading,
                Speed = p.Speed,
                FailDistance = p.FailDistance,
                WalkRunThreshold = p.WalkRunThreshold,
                ContextID = p.ContextId,
                HoldKeyToApply = p.HoldKeyToApply,
                ActionStamp = p.ActionStamp,
            };
        }

        /// <summary>
        /// Parameters of a move as the server's monsters use them, or with any of the choices a move has.
        /// </summary>
        private static MovementParameters MoveParams(Inputs inputs, bool turn)
        {
            var p = new MovementParameters();

            p.Speed = Speeds[inputs.Int(4)];

            if (inputs.Chance(2))
            {
                // as Monster_Navigation.GetMovementParameters
                p.CanWalk = false;

                if (!turn)
                {
                    p.FailWalk = true;
                    p.UseFinalHeading = true;
                    p.Sticky = true;
                    p.MoveAway = true;
                }

                return p;
            }

            if (inputs.Chance(6))
            {
                // away from the place or the object, and nothing else
                p.MoveTowards = false;
                p.MoveAway = true;
                p.MinDistance = inputs.Plain(2.0f, 14.0f);

                return p;
            }

            if (inputs.Chance(4))
                p.CanWalk = false;

            if (inputs.Chance(5))
                p.CanRun = false;

            if (inputs.Chance(6))
                p.CanCharge = false;

            if (inputs.Chance(6))
                p.CanSidestep = false;

            if (inputs.Chance(6))
                p.CanWalkBackwards = false;

            if (inputs.Chance(5))
                p.FailWalk = true;

            if (inputs.Chance(3))
            {
                p.UseFinalHeading = true;
                p.DesiredHeading = inputs.Plain(0.0f, 360.0f);
            }

            if (inputs.Chance(4))
                p.Sticky = true;

            if (inputs.Chance(4))
            {
                p.MoveAway = true;
                p.MinDistance = inputs.Plain(0.5f, 4.0f);
            }

            if (inputs.Chance(8))
                p.MoveTowards = false;

            if (inputs.Chance(6))
                p.UseSpheres = false;

            if (inputs.Chance(8))
                p.StopCompletely = false;

            if (inputs.Chance(8))
                p.CancelMoveTo = false;

            if (inputs.Chance(8))
                p.SetHoldKey = false;

            if (inputs.Chance(4))
                p.HoldKeyToApply = inputs.Chance(2) ? HoldKey.Run : HoldKey.None;

            if (inputs.Chance(4))
                p.DistanceToObject = inputs.Plain(0.1f, 3.0f);

            if (inputs.Chance(6))
                p.FailDistance = inputs.Plain(2.0f, 30.0f);

            if (inputs.Chance(4))
                p.WalkRunThreshold = inputs.Plain(0.5f, 15.0f);

            if (inputs.Chance(8))
                p.Speed = Speeds[inputs.Int(Speeds.Length)];

            return p;
        }

        private static Actor OtherOf(Actor actor, Inputs inputs)
        {
            var other = actor.Others[inputs.Int(actor.Others.Count)];

            return other == actor ? null : other;
        }

        private void Decide(Actor actor, Inputs inputs)
        {
            var old = actor.Old;
            var obj = actor.New;

            if (actor.Destroyed)
                return;

            if (actor.Gone)
            {
                // now and then one that is out of sight is taken out of the world before it comes back
                if (obj.CurCell == null && inputs.Chance(4))
                {
                    Both(actor, "leave world", () => old.leave_world(), () => obj.LeaveWorld());
                    return;
                }

                // back into the world, at home
                var home = actor.Home;

                Both(actor, "enter world", () => SameBits.Assert(old.enter_world(Inputs.Old(home)), obj.EnterWorld(home), actor.What + " entered the world"), () => { });

                actor.Gone = obj.CurCell == null;
                return;
            }

            if (placing && inputs.Chance(3))
            {
                Put(actor, inputs);
                return;
            }

            if (staling && inputs.Chance(2))
            {
                Track(actor, inputs);
                return;
            }

            switch (inputs.Int(50))
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                {
                    // as Creature.MoveTo and Monster.MoveToHome: a walk to a place
                    var goal = actor.Home;
                    var angle = inputs.Plain(0.0f, MathF.Tau);
                    var length = inputs.Plain(0.5f, 7.0f);

                    goal.Frame.Origin += new Vector3(MathF.Cos(angle) * length, MathF.Sin(angle) * length, 0);

                    var p = MoveParams(inputs, turn: false);

                    WakeUp(actor);
                    Both(actor, "MoveToPosition", () => old.MoveToPosition(Inputs.Old(goal), Old(p)), () => obj.MoveToPosition(goal, p));
                    break;
                }

                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                {
                    // as Monster.MoveTo: a run to another creature
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    var p = MoveParams(inputs, turn: false);

                    Both(actor, "MoveToObject", () => old.MoveToObject(other.Old, Old(p)), () => obj.MoveToObject(other.New, p));

                    old.UpdateTime = now;
                    obj.UpdateTime = now;

                    AssertSame(other, $"after it became the goal of a move at {now:R}");

                    // now and then it is left alone for long: what it waits for may never come
                    if (inputs.Chance(6))
                        actor.Patience = 12.0;

                    break;
                }

                case 11:
                case 12:
                {
                    // as Monster.TurnTo and Player.Rotate
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    var p = MoveParams(inputs, turn: true);
                    var alwaysTurn = inputs.Chance(3);

                    WakeUp(actor);

                    if (obj.MovementManager != null)
                    {
                        old.MovementManager.MoveToManager.AlwaysTurn = alwaysTurn;
                        obj.MovementManager.MoveToManager.AlwaysTurn = alwaysTurn;
                    }

                    Both(actor, "TurnToObject", () => SameBits.Assert(old.TurnToObject(other.Old, Old(p)), obj.TurnToObject(other.New, p), actor.What + " turn to object"), () => { });

                    old.MovementManager.MoveToManager.AlwaysTurn = false;
                    obj.MovementManager.MoveToManager.AlwaysTurn = false;
                    break;
                }

                case 13:
                case 14:
                {
                    var p = MoveParams(inputs, turn: true);

                    p.DesiredHeading = inputs.Plain(-90.0f, 450.0f);

                    WakeUp(actor);
                    Both(actor, "TurnToHeading", () => old.TurnToHeading(Old(p)), () => obj.TurnToHeading(p));
                    break;
                }

                case 15:
                case 16:
                {
                    // as Monster.MeleeAttack
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    Both(actor, "stick", () => old.stick_to_object(other.Old.ID), () => obj.StickToObject(other.New.Id));

                    AssertSame(other, $"after it was stuck to at {now:R}");
                    break;
                }

                case 17:
                    Both(actor, "unstick", () => old.unstick_from_object(), () => obj.UnstickFromObject());
                    break;

                case 18:
                case 19:
                {
                    // as WorldObject.ExecuteMotion: a change of stance
                    var style = actor.Motions.Styles[inputs.Int(actor.Motions.Styles.Length)];

                    Both(actor, "stance",
                        () =>
                        {
                            var interp = old.get_minterp();
                            var raw = new OldRawMotionState();

                            raw.ForwardCommand = 0;
                            raw.CurrentHoldKey = interp.RawState.CurrentHoldKey;
                            raw.CurrentStyle = style;

                            if (!old.IsMovingOrAnimating)
                                old.UpdateTime = now;

                            interp.RawState = raw;
                            interp.apply_raw_movement(true, true);
                        },
                        () =>
                        {
                            var interp = obj.GetMotionInterp();
                            var raw = new RawMotionState();

                            raw.ForwardCommand = 0;
                            raw.CurrentHoldKey = interp.RawState.CurrentHoldKey;
                            raw.CurrentStyle = style;

                            if (!obj.IsMovingOrAnimating)
                                obj.UpdateTime = now;

                            interp.RawState = raw;
                            interp.ApplyRawMovement(true, true);
                        });
                    break;
                }

                case 20:
                case 21:
                case 22:
                case 23:
                {
                    // as WorldObject.ApplyPhysicsMotion: a motion of the stance, or any motion the table knows
                    var style = inputs.Chance(4) || obj.MovementManager == null ? actor.Motions.Styles[inputs.Int(actor.Motions.Styles.Length)] : obj.MovementManager.MotionInterpreter.InterpretedState.CurrentStyle;
                    var motion = inputs.Chance(3) ? actor.Motions.Any[inputs.Int(actor.Motions.Any.Length)] : actor.Motions.CycleOf(inputs, style);
                    var speed = Speeds[inputs.Int(Speeds.Length)];

                    Both(actor, "motion",
                        () =>
                        {
                            var interp = old.get_minterp();
                            var raw = interp.RawState;
                            var allowJump = interp.motion_allows_jump(interp.InterpretedState.ForwardCommand) == WeenieError.None;

                            raw.CurrentStyle = style;
                            raw.ForwardCommand = motion;
                            raw.ForwardSpeed = speed;

                            if (!old.IsMovingOrAnimating)
                                old.UpdateTime = now;

                            interp.apply_raw_movement(true, allowJump);
                        },
                        () =>
                        {
                            var interp = obj.GetMotionInterp();
                            var raw = interp.RawState;
                            var allowJump = interp.MotionAllowsJump(interp.InterpretedState.ForwardCommand) == WeenieError.None;

                            raw.CurrentStyle = style;
                            raw.ForwardCommand = motion;
                            raw.ForwardSpeed = speed;

                            if (!obj.IsMovingOrAnimating)
                                obj.UpdateTime = now;

                            interp.ApplyRawMovement(true, allowJump);
                        });
                    break;
                }

                case 24:
                case 25:
                case 26:
                {
                    // as Player.OnMoveToState_ClientMethod: a key is pressed or let go
                    var key = inputs.Chance(3) ? actor.Motions.Any[inputs.Int(actor.Motions.Any.Length)] : Keys[inputs.Int(Keys.Length)];
                    var press = !inputs.Chance(3);
                    var times = inputs.Chance(4) ? 2 + inputs.Int(8) : 1;

                    var p = new MovementParameters();

                    p.HoldKeyToApply = inputs.Chance(2) ? HoldKey.Run : HoldKey.None;

                    if (inputs.Chance(4))
                        p.Speed = Speeds[inputs.Int(Speeds.Length)];

                    if (inputs.Chance(6))
                        p.SetHoldKey = false;

                    if (inputs.Chance(8))
                        p.Autonomous = true;

                    if (inputs.Chance(8))
                        p.DisableJumpDuringLink = true;

                    WakeUp(actor);

                    for (var i = 0; i < times; i++)
                    {
                        if (press)
                            Both(actor, "DoMotion", () => SameBits.Assert((uint)old.DoMotion(key, Old(p)), (uint)obj.DoMotion(key, p), $"{actor.What} DoMotion {key:X8}"), () => { });
                        else
                            Both(actor, "StopMotion", () => SameBits.Assert((uint)old.StopMotion(key, Old(p), true), (uint)obj.StopMotion(key, p, true), $"{actor.What} StopMotion {key:X8}"), () => { });
                    }

                    break;
                }

                case 27:
                case 28:
                {
                    // as Player.OnMoveToState_ServerMethod: the state of a player's keys as its client sent it
                    var forward = inputs.Chance(3) ? (uint)MotionCommand.Ready : Keys[inputs.Int(4)];
                    var forwardKey = inputs.Chance(2) ? HoldKey.Run : inputs.Chance(2) ? HoldKey.None : HoldKey.Invalid;
                    var sidestep = inputs.Chance(2) ? 0 : Keys[6 + inputs.Int(2)];
                    var sidestepKey = inputs.Chance(2) ? HoldKey.Run : HoldKey.Invalid;
                    var turn = inputs.Chance(2) ? 0 : Keys[4 + inputs.Int(2)];
                    var turnKey = inputs.Chance(2) ? HoldKey.Run : HoldKey.Invalid;
                    var holdKey = inputs.Chance(2) ? HoldKey.Run : HoldKey.None;
                    var speed = inputs.Chance(4) ? Speeds[inputs.Int(Speeds.Length)] : 1.0f;
                    var style = inputs.Chance(4) || obj.MovementManager == null ? actor.Motions.Styles[inputs.Int(actor.Motions.Styles.Length)] : obj.MovementManager.MotionInterpreter.RawState.CurrentStyle;

                    WakeUp(actor);

                    Both(actor, "key state",
                        () =>
                        {
                            var interp = old.get_minterp();
                            var raw = interp.RawState;

                            raw.CurrentHoldKey = holdKey;
                            raw.CurrentStyle = style;
                            raw.ForwardCommand = forward;
                            raw.ForwardHoldKey = forwardKey;
                            raw.ForwardSpeed = speed;
                            raw.SideStepCommand = sidestep;
                            raw.SideStepHoldKey = sidestepKey;
                            raw.SideStepSpeed = speed;
                            raw.TurnCommand = turn;
                            raw.TurnHoldKey = turnKey;
                            raw.TurnSpeed = speed;

                            interp.apply_raw_movement(true, interp.motion_allows_jump(interp.InterpretedState.ForwardCommand) == WeenieError.None);
                        },
                        () =>
                        {
                            var interp = obj.GetMotionInterp();
                            var raw = interp.RawState;

                            raw.CurrentHoldKey = holdKey;
                            raw.CurrentStyle = style;
                            raw.ForwardCommand = forward;
                            raw.ForwardHoldKey = forwardKey;
                            raw.ForwardSpeed = speed;
                            raw.SideStepCommand = sidestep;
                            raw.SideStepHoldKey = sidestepKey;
                            raw.SideStepSpeed = speed;
                            raw.TurnCommand = turn;
                            raw.TurnHoldKey = turnKey;
                            raw.TurnSpeed = speed;

                            interp.ApplyRawMovement(true, interp.MotionAllowsJump(interp.InterpretedState.ForwardCommand) == WeenieError.None);
                        });
                    break;
                }

                case 29:
                {
                    // as Player.HandleActionJump
                    var velocity = new Vector3(inputs.Plain(-3.0f, 3.0f), inputs.Plain(-1.0f, 6.0f), inputs.Plain(2.0f, 9.0f));

                    WakeUp(actor);

                    Both(actor, "jump",
                        () =>
                        {
                            old.TransientState &= ~(OldTransientStateFlags.Contact | OldTransientStateFlags.WaterContact);
                            old.calc_acceleration();
                            old.set_on_walkable(false);
                            old.set_local_velocity(velocity, false);
                            old.RemoveLinkAnimations();
                            old.MovementManager.MotionInterpreter.PendingMotions.Clear();
                            old.IsAnimating = false;
                        },
                        () =>
                        {
                            obj.TransientState &= ~(TransientStateFlags.Contact | TransientStateFlags.WaterContact);
                            obj.CalcAcceleration();
                            obj.SetOnWalkable(false);
                            obj.SetLocalVelocity(velocity, false);
                            obj.RemoveLinkAnimations();
                            obj.MovementManager.MotionInterpreter.PendingMotions.Clear();
                            obj.IsAnimating = false;
                        });
                    break;
                }

                case 30:
                {
                    switch (inputs.Int(4))
                    {
                        case 0:
                            // as Creature.Die and the end of a spell cast
                            Both(actor, "StopCompletely", () => old.StopCompletely(true), () => obj.StopCompletely(true));
                            break;

                        case 1:
                            if (obj.MovementManager == null)
                                break;

                            Both(actor, "interpreter StopCompletely",
                                () => SameBits.Assert((uint)old.MovementManager.MotionInterpreter.StopCompletely(), (uint)obj.MovementManager.MotionInterpreter.StopCompletely(), actor.What + " interpreter StopCompletely"),
                                () => { });
                            break;

                        case 2:
                            Both(actor, "cancel_moveto", () => old.cancel_moveto(), () => obj.CancelMoveTo());
                            break;

                        default:
                            // as Monster.CancelMoveTo
                            Both(actor, "CancelMoveTo",
                                () =>
                                {
                                    old.MovementManager.MoveToManager.CancelMoveTo(WeenieError.ActionCancelled);
                                    old.MovementManager.MoveToManager.FailProgressCount = 0;
                                },
                                () =>
                                {
                                    obj.MovementManager.MoveToManager.CancelMoveTo(WeenieError.ActionCancelled);
                                    obj.MovementManager.MoveToManager.FailProgressCount = 0;
                                });
                            break;
                    }

                    break;
                }

                case 31:
                case 32:
                    if (obj.MovementManager != null)
                        Direct(actor, inputs);

                    break;

                case 33:
                case 34:
                {
                    // thrown, as by a blow
                    var velocity = new Vector3(inputs.Plain(-6.0f, 6.0f), inputs.Plain(-6.0f, 6.0f), inputs.Plain(-1.0f, 8.0f));

                    Both(actor, "set_velocity", () => old.set_velocity(velocity, true), () => obj.SetVelocity(velocity, true));
                    break;
                }

                case 35:
                {
                    if (inputs.Chance(2))
                    {
                        // out of sight, as one that walks off the loaded world: it waits on its own list to be forgotten
                        Both(actor, "leave visibility", () => old.leave_visibility(), () => obj.LeaveVisibility());
                    }
                    else
                    {
                        // out of the world, as one that dies; the ones that watch it are told
                        Both(actor, "leave world", () => old.leave_world(), () => obj.LeaveWorld());
                    }

                    actor.Gone = true;

                    foreach (var other in actor.Others)
                        AssertSame(other, $"after {actor.What} left the world at {now:R}");

                    break;
                }

                case 36:
                {
                    // Nothing on a server constrains an object, and the library's leash is the retail client's, which ACE.Server's is not:
                    // ClientRoleTests has it. Here only the letting go, which the teleport hook does on a server too.
                    Both(actor, "Unconstrain",
                        () =>
                        {
                            if (old.PositionManager != null)
                                old.PositionManager.Unconstrain();
                        },
                        () =>
                        {
                            if (obj.PositionManager != null)
                                obj.PositionManager.Unconstrain();
                        });

                    break;
                }

                case 37:
                {
                    var degrees = inputs.Plain(-180.0f, 540.0f);

                    Both(actor, "set_heading", () => old.set_heading(degrees, true), () => obj.SetHeading(degrees, true));
                    break;
                }

                case 38:
                {
                    // put somewhere else at once, as a creature that is sent home
                    var home = actor.Home;
                    var sliding = inputs.Chance(2);

                    Both(actor, "teleport hook", () => old.teleport_hook(true), () => obj.TeleportHook());

                    Both(actor, "SetPositionSimple", () => SameBits.Assert((uint)old.SetPositionSimple(Inputs.Old(home), sliding), (uint)obj.SetPositionSimple(home, sliding), actor.What + " set position"), () => { });

                    foreach (var other in actor.Others)
                        AssertSame(other, $"after {actor.What} was put home at {now:R}");

                    break;
                }

                case 39:
                {
                    // as CommandInterpreter for an exhausted player
                    Both(actor, "report_exhaustion", () => old.report_exhaustion(), () => obj.ReportExhaustion());
                    break;
                }

                case 40:
                case 41:
                case 42:
                    Watch(actor, inputs);
                    break;

                default:
                    Track(actor, inputs);
                    break;
            }
        }

        /// <summary>
        /// The tables of who sees whom are told something directly, as the server's game code does, and each of a pair is compared after.
        /// </summary>
        private void Track(Actor actor, Inputs inputs)
        {
            var old = actor.Old;
            var obj = actor.New;
            var other = OtherOf(actor, inputs);

            if (other == null)
                return;

            switch (inputs.Int(18))
            {
                case 0:
                case 1:
                    // as a monster that was attacked
                    Both(actor, "AddRetaliateTarget", () => old.ObjMaint.AddRetaliateTarget(other.Old), () => obj.ObjMaint.AddRetaliateTarget(other.New));
                    break;

                case 2:
                    Both(actor, "ClearRetaliateTargets", () => old.ObjMaint.ClearRetaliateTargets(), () => obj.ObjMaint.ClearRetaliateTargets());
                    break;

                case 3:
                    Both(actor, "RemoveObject", () => old.ObjMaint.RemoveObject(other.Old), () => obj.ObjMaint.RemoveObject(other.New));
                    break;

                case 4:
                    // as the server for a player on every tick
                    Both(actor, "DestroyObjects", () => SameBits.Assert(old.ObjMaint.DestroyObjects().Count, obj.ObjMaint.DestroyObjects(), actor.What + " objects forgotten"), () => { });
                    break;

                case 5:
                case 6:
                {
                    var created = new List<PhysicsObj>();

                    Both(actor, "handle_visible_cells", () =>
                    {
                        var expected = old.handle_visible_cells();

                        obj.HandleVisibleCells(created);

                        SameBits.Assert(string.Join(" ", expected.Select(o => o.ID.ToString("X8"))), string.Join(" ", created.Select(o => o.Id.ToString("X8"))), actor.What + " objects to tell the client of");
                    }, () => { });

                    break;
                }

                case 7:
                    Both(actor, "handle_visible_cells_non_player", () => old.handle_visible_cells_non_player(), () => obj.HandleVisibleCellsNonPlayer());
                    break;

                case 8:
                case 9:
                    Both(actor, "handle_visible_obj", () => SameBits.Assert(old.handle_visible_obj(other.Old), obj.HandleVisibleObj(other.New), actor.What + " handle visible object"), () => { });
                    break;

                case 10:
                    if (inputs.Chance(2))
                        Both(actor, "AddKnownObject", () => SameBits.Assert(old.ObjMaint.AddKnownObject(other.Old), obj.ObjMaint.AddKnownObject(other.New), actor.What + " add known object"), () => { });
                    else
                        Both(actor, "RemoveKnownObject", () => SameBits.Assert(old.ObjMaint.RemoveKnownObject(other.Old), obj.ObjMaint.RemoveKnownObject(other.New), actor.What + " remove known object"), () => { });

                    break;

                case 11:
                    if (inputs.Chance(2))
                        Both(actor, "AddVisibleObject", () => SameBits.Assert(old.ObjMaint.AddVisibleObject(other.Old), obj.ObjMaint.AddVisibleObject(other.New), actor.What + " add visible object"), () => { });
                    else
                        Both(actor, "RemoveVisibleObject", () => SameBits.Assert(old.ObjMaint.RemoveVisibleObject(other.Old), obj.ObjMaint.RemoveVisibleObject(other.New), actor.What + " remove visible object"), () => { });

                    break;

                case 12:
                {
                    // Half of the time one that is on the list already: put on it again its time stays, and taken off it stays when
                    // its time has come.
                    queued.Clear();
                    obj.ObjMaint.GetDestructionQueue(queued);

                    if (queued.Count > 0 && inputs.Chance(2))
                    {
                        var listed = queued[inputs.Int(queued.Count)].Key;

                        other = actors.FirstOrDefault(a => ReferenceEquals(a.New, listed)) ?? other;
                    }

                    if (inputs.Chance(2))
                        Both(actor, "AddObjectToBeDestroyed", () => SameBits.Assert(old.ObjMaint.AddObjectToBeDestroyed(other.Old), obj.ObjMaint.AddObjectToBeDestroyed(other.New), actor.What + " add object to be destroyed"), () => { });
                    else
                        Both(actor, "RemoveObjectToBeDestroyed", () => SameBits.Assert(old.ObjMaint.RemoveObjectToBeDestroyed(other.Old), obj.ObjMaint.RemoveObjectToBeDestroyed(other.New), actor.What + " remove object to be destroyed"), () => { });

                    break;
                }

                case 15:
                case 16:
                {
                    // as a creature that is given what it may attack, whatever the other is: the rules of who attacks whom
                    var them = new List<PhysicsObj> { other.New };

                    Both(actor, "AddVisibleTargets", () => old.ObjMaint.AddVisibleTargets(new List<OldPhysicsObj> { other.Old }), () => obj.ObjMaint.AddVisibleTargets(them));
                    break;
                }

                case 13:
                    Both(actor, "RemoveKnownPlayer", () => SameBits.Assert(old.ObjMaint.RemoveKnownPlayer(other.Old), obj.ObjMaint.RemoveKnownPlayer(other.New), actor.What + " remove known player"), () => { });
                    break;

                case 14:
                    Both(actor, "remove_visible_cells", () => old.remove_visible_cells(), () => obj.RemoveVisibleCells());
                    break;

                default:
                {
                    // now and then a creature is gone for good, as when it dies or its landblock is unloaded
                    if (!(staling && obj.IsPlayer) && !inputs.Chance(3))
                        break;

                    if (staling && obj.IsPlayer)
                    {
                        // Some monsters know the player without its knowing them: it forgot them, as when their time on its list of objects
                        // to forget came, and they were given it as a target after. Those keep it on their lists when it is destroyed.
                        foreach (var monster in actor.Others)
                        {
                            if (monster == actor || monster.Destroyed || monster.New.IsPlayer || !inputs.Chance(2))
                                continue;

                            Both(actor, "RemoveObject", () => old.ObjMaint.RemoveObject(monster.Old), () => obj.ObjMaint.RemoveObject(monster.New));

                            Both(monster, "AddVisibleTargets", () => monster.Old.ObjMaint.AddVisibleTargets(new List<OldPhysicsObj> { old }), () => monster.New.ObjMaint.AddVisibleTargets(new List<PhysicsObj> { obj }));

                            // and some of them it attacked
                            if (inputs.Chance(2))
                                Both(monster, "AddRetaliateTarget", () => monster.Old.ObjMaint.AddRetaliateTarget(old), () => monster.New.ObjMaint.AddRetaliateTarget(obj));
                        }
                    }

                    Both(actor, "DestroyObject", () => old.DestroyObject(), () => obj.DestroyObject());

                    actor.Destroyed = true;

                    if (staling)
                    {
                        // The server holds the host object weakly, and it is freed some time after. From then on the creature is one that
                        // no longer exists, and has no kind.
                        actor.ListedWhenFreed = actors.Count(a => a != actor && ListsAsPlayer(a, obj));

                        old.WeenieObj.WorldObjectInfo.WorldObjectRef.SetTarget(null);
                        actor.Weenie.Stale = true;

                        // a monster can still be given it: the rules of who attacks whom then ask a creature without a kind
                        foreach (var monster in actor.Others)
                        {
                            if (monster == actor || monster.Destroyed || monster.New.IsPlayer || !inputs.Chance(3))
                                continue;

                            Both(monster, "AddVisibleTargets", () => monster.Old.ObjMaint.AddVisibleTargets(new List<OldPhysicsObj> { old }), () => monster.New.ObjMaint.AddVisibleTargets(new List<PhysicsObj> { obj }));
                        }
                    }

                    break;
                }
            }

            AssertSame(other, $"after {actor.What} changed its tables at {now:R}");
        }

        /// <summary>
        /// Both sides draw the same random numbers: the thread's generator starts again from a seed before each side's call.
        /// </summary>
        private static void SeedRandom(int seed)
        {
            ((ThreadLocal<Random>)RandomOfThread.GetValue(null)).Value = new Random(seed);
        }

        private void Count(string what)
        {
            placements[what] = placements.GetValueOrDefault(what) + 1;
        }

        /// <summary>
        /// A place for a creature to be put: where another one stands, its own home, where it is, or a little off any of them, now and then in the air or in the ground.
        /// </summary>
        private WorldPosition PlaceToBePut(Actor actor, Inputs inputs)
        {
            var pos = actor.New.CurCell != null ? actor.New.Position : actor.Home;

            switch (inputs.Int(6))
            {
                case 0:
                case 1:
                {
                    var other = actor.Others[inputs.Int(actor.Others.Count)];

                    if (other.New.CurCell != null)
                        pos = other.New.Position;

                    break;
                }

                case 2:
                    pos = actor.Home;
                    break;

                case 3:
                {
                    // any creature of the test, which may be in another landblock
                    var other = actors[inputs.Int(actors.Count)];

                    if (other.New.CurCell != null)
                        pos = other.New.Position;

                    break;
                }

                case 4:
                    // on the edge of its landblock, where a place scattered around it can be over the edge
                    if ((pos.Cell & 0xFFFF) < 0x100)
                    {
                        var edge = inputs.Chance(2) ? 0.7f : 191.3f;

                        if (inputs.Chance(2))
                            pos.Frame.Origin.X = edge;
                        else
                            pos.Frame.Origin.Y = edge;

                        pos.Cell = LandDefs.GetOutdoorCell(pos.Cell, pos.Frame.Origin);
                        pos.Frame.Origin.Z = world.GetLandblock(pos.Cell | 0xFFFF).GetZ(pos.Frame.Origin);

                        Count("on the edge of a landblock");
                    }

                    break;
            }

            pos.Frame.Origin += new Vector3(inputs.Plain(-0.6f, 0.6f), inputs.Plain(-0.6f, 0.6f), inputs.Chance(4) ? inputs.Plain(-1.5f, 4.0f) : inputs.Plain(0.0f, 0.3f));

            return pos;
        }

        /// <summary>
        /// The creature is put somewhere by its host, or made the watcher of another directly.
        /// </summary>
        private void Put(Actor actor, Inputs inputs)
        {
            var old = actor.Old;
            var obj = actor.New;

            switch (inputs.Int(10))
            {
                case 0:
                case 1:
                case 2:
                {
                    var pos = PlaceToBePut(actor, inputs);
                    var flags = PlacementFlags[inputs.Int(PlacementFlags.Length)];

                    // a request with a radius is tried twenty times around the place, one without is not tried at all
                    var radius = inputs.Chance(3) ? -1.0f : inputs.Plain(0.5f, 6.0f);
                    var seed = inputs.Int(1 << 20);
                    var what = $"{actor.What} set position {flags} radius {radius} at {pos.Cell:X8} {pos.Frame.Origin}";

                    Both(actor, "SetPosition",
                        () =>
                        {
                            var oldRequest = radius < 0 ? new OldSetPosition(Inputs.Old(pos), (OldSetPositionFlags)(int)flags) : new OldSetPosition(Inputs.Old(pos), (OldSetPositionFlags)(int)flags, radius);
                            var request = radius < 0 ? new SetPosition(pos, flags) : new SetPosition(pos, flags, radius);

                            SeedRandom(seed);

                            var expected = old.SetPosition(oldRequest);

                            SeedRandom(seed);

                            var actual = obj.SetPosition(request);

                            SameBits.Assert((uint)expected, (uint)actual, what + " result");
                            SameBits.Assert(oldRequest.Pos, request.Pos, what + ": the place of the request after");

                            Count("SetPosition " + actual);

                            if (actual == SetPositionError.OK && (flags & SetPositionFlags.Scatter) != 0 && radius > 0 && obj.CurCell != null && Vector3.Distance(obj.Position.Frame.Origin, request.Pos.Frame.Origin) > 0.3f)
                                Count("scattered to another place");
                        },
                        () => { });

                    foreach (var other in actor.Others)
                        AssertSame(other, $"after {what} at {now:R}");

                    break;
                }

                case 3:
                case 4:
                {
                    // as a generator that scatters what it makes: the host keeps the request, and a placement goes to it and not to the place asked for
                    var pos = PlaceToBePut(actor, inputs);
                    var radius = inputs.Plain(0.5f, 6.0f);
                    var flags = inputs.Chance(4) ? SetPositionFlags.Placement | SetPositionFlags.Slide : SetPositionFlags.Placement;
                    var seed = inputs.Int(1 << 20);
                    var home = actor.Home;
                    var what = $"{actor.What} scattered within {radius} of {pos.Cell:X8} {pos.Frame.Origin}";

                    Both(actor, "SetPosition scattered",
                        () =>
                        {
                            actor.WorldObject.ScatterPos = new OldSetPosition(Inputs.Old(pos), OldSetPositionFlags.RandomScatter, radius);
                            obj.ScatterPos = new SetPosition(pos, SetPositionFlags.RandomScatter, radius);

                            try
                            {
                                SeedRandom(seed);

                                var expected = old.SetPosition(new OldSetPosition(Inputs.Old(home), (OldSetPositionFlags)(int)flags));

                                SeedRandom(seed);

                                var actual = obj.SetPosition(new SetPosition(home, flags));

                                SameBits.Assert((uint)expected, (uint)actual, what + " result");
                                SameBits.Assert((int)actor.WorldObject.ScatterPos.Flags, (int)obj.ScatterPos.Flags, what + ": the flags the host's request has after");

                                Count("scattered " + actual);

                                if (actual == SetPositionError.OK && obj.CurCell != null && Vector3.Distance(obj.Position.Frame.Origin, pos.Frame.Origin) > 0.3f)
                                    Count("scattered to another place");
                            }
                            finally
                            {
                                actor.WorldObject.ScatterPos = null;
                                obj.ScatterPos = null;
                            }
                        },
                        () => { });

                    foreach (var other in actor.Others)
                        AssertSame(other, $"after {what} at {now:R}");

                    break;
                }

                case 5:
                case 6:
                case 7:
                {
                    // as Player.UpdatePlayerPosition: the client says where its player is, and the server moves it there
                    var pos = obj.Position;

                    if (inputs.Chance(10))
                        pos = PlaceToBePut(actor, inputs);
                    else
                    {
                        var length = inputs.Chance(8) ? inputs.Plain(3.0f, 12.0f) : inputs.Plain(0.0f, 1.2f);
                        var angle = inputs.Plain(0.0f, MathF.Tau);

                        pos.Frame.Origin += new Vector3(MathF.Cos(angle) * length, MathF.Sin(angle) * length, inputs.Chance(6) ? inputs.Plain(-0.5f, 2.0f) : 0);
                        pos.Frame.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle);
                    }

                    var teleporting = inputs.Chance(6);
                    var forcePos = !inputs.Chance(5);
                    var stepped = inputs.Chance(2);
                    var nameTheCell = !inputs.Chance(4);
                    var blockCell = obj.Position.Cell;
                    var name = stepped ? "UpdateObjectServerNew" : "UpdateObjectServer";

                    // a place that is too far to be moved to
                    var far = inputs.Chance(12) && !teleporting && (pos.Cell & 0xFFFF) < 0x100 && pos.Cell >> 24 < 0xFD;

                    if (far)
                    {
                        pos.Cell += 0x02000000;
                        nameTheCell = true;
                    }

                    // the object was last updated some time ago, as one that was not active is
                    var late = inputs.Chance(3) ? inputs.Plain(0.15f, 1.5f) : 0.0f;

                    var frozen = stepped && inputs.Chance(8);

                    var what = $"{actor.What} {name} (force {forcePos}, teleporting {teleporting}, cell named {nameTheCell}, far {far}, late {late}, frozen {frozen}) to {pos.Cell:X8} {pos.Frame.Origin}";

                    Both(actor, name,
                        () =>
                        {
                            var oldCell = OldLScape.get_landcell(pos.Cell);
                            var cell = world.GetLandCell(pos.Cell);

                            SameBits.Assert(oldCell != null, cell != null, what + ": the cell of the place is there");

                            // the server does nothing for a place whose cell it does not have
                            if (cell == null)
                                return;

                            actor.WorldObject.Teleporting = teleporting;
                            actor.Weenie.Teleporting = teleporting;

                            var wasFrozen = (obj.State & PhysicsState.Frozen) != 0;

                            if (frozen)
                            {
                                old.State |= PhysicsState.Frozen;
                                obj.State |= PhysicsState.Frozen;

                                Count("frozen");
                            }

                            old.UpdateTime -= late;
                            obj.UpdateTime -= late;

                            if (late > 0)
                                Count("a late update");

                            if (far)
                                Count("two landblocks away");

                            try
                            {
                                old.set_request_pos(pos.Frame.Origin, pos.Frame.Orientation, nameTheCell ? oldCell : null, blockCell);
                                obj.SetRequestPos(pos.Frame.Origin, pos.Frame.Orientation, nameTheCell ? cell : null, blockCell);

                                SameBits.Assert(old.RequestPos, obj.RequestPos, what + ": the requested place");

                                var expected = stepped ? old.update_object_server_new(forcePos) : old.update_object_server(forcePos);
                                var actual = stepped ? obj.UpdateObjectServerNew(forcePos) : obj.UpdateObjectServer(forcePos);

                                SameBits.Assert(expected, actual, what + " reached the place");
                                SameBits.Assert(old.UpdateTime, obj.UpdateTime, what + " update time");
                                SameBits.Assert(old.RequestPos, obj.RequestPos, what + ": the requested place after");

                                Count($"{name} {actual}");

                                if (teleporting)
                                    Count(name + " teleporting");
                            }
                            finally
                            {
                                actor.WorldObject.Teleporting = false;
                                actor.Weenie.Teleporting = false;

                                if (frozen && !wasFrozen)
                                {
                                    old.State &= ~PhysicsState.Frozen;
                                    obj.State &= ~PhysicsState.Frozen;
                                }
                            }
                        },
                        () => { });

                    foreach (var other in actor.Others)
                        AssertSame(other, $"after {what} at {now:R}");

                    break;
                }

                default:
                {
                    // as the managers of a move or a hold make one object the watcher of another, but directly
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    var radius = inputs.Plain(0.1f, 3.0f);
                    var quantum = inputs.Chance(3) ? 0.0 : inputs.Plain(0.1f, 2.0f);

                    Both(actor, "add_voyeur", () => old.add_voyeur(other.Old.ID, radius, quantum), () => obj.AddVoyeur(other.New.Id, radius, quantum));

                    AssertSame(other, $"after it was made a watcher of {actor.What} at {now:R}");
                    break;
                }
            }
        }

        /// <summary>
        /// The object is told to watch another, as the managers tell it for a move or a hold, but by itself.
        /// </summary>
        private void Watch(Actor actor, Inputs inputs)
        {
            var old = actor.Old;
            var obj = actor.New;

            switch (inputs.Int(5))
            {
                case 0:
                case 1:
                {
                    var other = OtherOf(actor, inputs);

                    // another creature, one that is not there, or none
                    var id = inputs.Chance(5) ? 0 : inputs.Chance(5) ? 0x80FFFF00 + (uint)inputs.Int(8) : other != null ? other.New.Id : actor.New.Id;
                    // The context is 0, as from every caller of a server. For another one the library has retail's rule and the server's
                    // physics its own (AWatcher_KeepsItsContextWhenItsTargetTellsOfItself). One is still drawn, so that the scenes stay
                    // the ones they were.
                    if (inputs.Chance(4))
                        inputs.Int(3);

                    const uint context = 0;
                    var radius = inputs.Plain(0.1f, 3.0f);
                    var quantum = inputs.Chance(3) ? 0.0 : inputs.Plain(0.1f, 2.0f);

                    Both(actor, "set_target", () => old.set_target(context, id, radius, quantum), () => obj.SetTarget(context, id, radius, quantum));

                    if (other != null)
                        AssertSame(other, $"after it was watched at {now:R}");

                    if (inputs.Chance(4))
                        actor.Patience = 12.0;

                    break;
                }

                case 2:
                    Both(actor, "clear_target", () => old.clear_target(), () => obj.ClearTarget());
                    break;

                case 3:
                {
                    var quantum = inputs.Plain(0.0f, 3.0f);

                    Both(actor, "set_target_quantum", () => old.set_target_quantum(quantum), () => obj.SetTargetQuantum(quantum));
                    break;
                }

                default:
                {
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    Both(actor, "remove_voyeur", () => SameBits.Assert(old.remove_voyeur(other.Old.ID), obj.RemoveVoyeur(other.New.Id), actor.What + " remove voyeur"), () => { });
                    break;
                }
            }
        }

        /// <summary>
        /// The calls of the motion interpreter that the server's game code does not make: the ones a client makes for its own character,
        /// and for the objects the server tells it about.
        /// </summary>
        private void Direct(Actor actor, Inputs inputs)
        {
            var oldInterp = actor.Old.MovementManager.MotionInterpreter;
            var interp = actor.New.MovementManager.MotionInterpreter;

            switch (inputs.Int(7))
            {
                case 0:
                {
                    var extent = inputs.Plain(-0.2f, 1.3f);
                    var stamina = inputs.Int(40);

                    Both(actor, "interpreter jump",
                        () =>
                        {
                            // see "jump is allowed"
                            var same = interp.PendingMotions.Count != 1;
                            var expected = (uint)oldInterp.jump(extent, stamina);
                            var actual = (uint)interp.Jump(extent, stamina);

                            if (same)
                                SameBits.Assert(expected, actual, actor.What + " jump");
                        },
                        () => { });
                    break;
                }

                case 1:
                    Both(actor, "charge_jump",
                        () =>
                        {
                            // The library refuses as the retail client does: an object that has fallen or sleeps. ACE.Server's physics
                            // refuses one that falls, and lets a sleeping one charge.
                            var forward = interp.InterpretedState.ForwardCommand;
                            var same = forward != (uint)MotionCommand.Fallen && forward != (uint)MotionCommand.Falling && forward != (uint)MotionCommand.Sleeping;
                            var expected = oldInterp.charge_jump();
                            var actual = (int)interp.ChargeJump();

                            if (same)
                                SameBits.Assert(expected, actual, actor.What + " charge jump");
                        },
                        () => { });
                    break;

                case 2:
                {
                    var run = inputs.Chance(2);
                    var cancel = inputs.Chance(2);

                    Both(actor, "set_hold_run", () => oldInterp.set_hold_run(run ? 1 : 0, cancel), () => interp.SetHoldRun(run, cancel));
                    break;
                }

                case 3:
                {
                    var key = inputs.Chance(2) ? HoldKey.None : inputs.Chance(2) ? HoldKey.Run : HoldKey.Invalid;
                    var cancel = inputs.Chance(2);

                    Both(actor, "SetHoldKey", () => oldInterp.SetHoldKey(key, cancel), () => interp.SetHoldKey(key, cancel));
                    break;
                }

                case 4:
                case 5:
                {
                    // as a client is told what another object does
                    var style = actor.Motions.Styles[inputs.Int(actor.Motions.Styles.Length)];
                    var forward = inputs.Chance(3) ? actor.Motions.CycleOf(inputs, style) : Keys[inputs.Int(4)];
                    var sidestep = inputs.Chance(2) ? 0 : Keys[6 + inputs.Int(2)];
                    var turn = inputs.Chance(2) ? 0 : Keys[4 + inputs.Int(2)];
                    var speed = Speeds[inputs.Int(Speeds.Length)];
                    var actionCount = inputs.Int(3);
                    var actions = new List<(uint Action, float Speed, int Stamp, bool Autonomous)>();

                    // a stamp has 15 bits in a message; with more, the server's physics and the retail client's rule give different answers
                    for (var i = 0; i < actionCount; i++)
                        actions.Add((actor.Motions.Any[inputs.Int(actor.Motions.Any.Length)], Speeds[inputs.Int(4)], inputs.Int(0x8000), inputs.Chance(2)));

                    Both(actor, "move_to_interpreted_state",
                        () =>
                        {
                            var oldState = new OldInterpretedMotionState();

                            oldState.CurrentStyle = style;
                            oldState.ForwardCommand = forward;
                            oldState.ForwardSpeed = speed;
                            oldState.SideStepCommand = sidestep;
                            oldState.SideStepSpeed = speed;
                            oldState.TurnCommand = turn;
                            oldState.TurnSpeed = speed;

                            foreach (var action in actions)
                                oldState.AddAction(action.Action, action.Speed, action.Stamp, action.Autonomous);

                            var state = new InterpretedMotionState();

                            state.CurrentStyle = style;
                            state.ForwardCommand = forward;
                            state.ForwardSpeed = speed;
                            state.SideStepCommand = sidestep;
                            state.SideStepSpeed = speed;
                            state.TurnCommand = turn;
                            state.TurnSpeed = speed;

                            foreach (var action in actions)
                                state.AddAction(action.Action, action.Speed, action.Stamp, action.Autonomous);

                            SameBits.Assert(oldInterp.move_to_interpreted_state(oldState), interp.MoveToInterpretedState(state), actor.What + " move to interpreted state");
                        },
                        () => { });
                    break;
                }

                default:
                    Both(actor, "HitGround", () => oldInterp.HitGround(), () => interp.HitGround());
                    break;
            }
        }
    }
}
