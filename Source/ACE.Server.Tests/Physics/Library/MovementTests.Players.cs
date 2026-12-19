using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;

using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Database;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Physics.Common;
using ACE.Server.WorldObjects;

using OldLScape = global::ACE.Server.Physics.Common.LScape;
using OldTransientStateFlags = global::ACE.Server.Physics.TransientStateFlags;
using EnvCell = global::ACE.Physics.Common.EnvCell;
using MovementParameters = global::ACE.Physics.Common.MovementParameters;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using Position = global::ACE.Entity.Position;
using TransientStateFlags = global::ACE.Physics.Common.TransientStateFlags;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Players, as the server's own Player class on the server's side. The server steps the physics of a player killer and of a player killer lite
    /// itself, which it calls "fast tick" and which is every player of a server with pk_server set. Any other player it moves to where its client
    /// says it is.<para />
    /// The calls are the ones of Player_Tick, Player_Move2, Player.HandleActionJump and WorldObject.ApplyPhysicsMotion.
    /// </summary>
    public partial class MovementTests
    {
        /// <summary>
        /// Set by the scenes of players: a player is told what its client tells the server, and updated by the rule of Player.UpdateObjectPhysics.
        /// </summary>
        private bool players;

        private static bool playersPatched;

        /// <summary>
        /// The landblocks the players start in and the ones around them. RunAll names the neighbours of these and of no other.
        /// </summary>
        private readonly HashSet<uint> playerBlocks = new HashSet<uint>();

        /// <summary>
        /// The server's player. It has no session and no account, and notes what its physics object tells it.
        /// </summary>
        private sealed class RigPlayer : Player
        {
            public readonly List<string> Events = new List<string>();

            public RigPlayer(Weenie weenie, ObjectGuid guid) : base(weenie, guid, 1)
            {
            }

            public override void OnCollideObject(WorldObject target)
            {
                Events.Add($"hit {target.Guid.Full:X8}");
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
        /// The library's host object of a player. It reads from the server's player what the server's own host object reads from it,
        /// each time it is asked, as Physics/Common/WeenieObject does.
        /// </summary>
        private sealed class PlayerWeenie : RigWeenie
        {
            private readonly Player player;

            public PlayerWeenie(uint id, Player player) : base(id, player.GetCreatureSkill(Skill.Run).Current)
            {
                this.player = player;
            }

            public override bool IsPlayer => true;

            public override bool IsPK => player.IsPK;

            public override bool IsPKLite => player.IsPKL;

            public override bool IsImpenetrable => player.PlayerKillerStatus == PlayerKillerStatus.Free;

            public override bool LastContact => player.LastContact;

            public override bool InqJumpVelocity(float extent, out float velocityZ)
            {
                var capacity = EncumbranceSystem.EncumbranceCapacity((int)player.Strength.Current, player.AugmentationIncreasedCarryingCapacity);
                var burden = EncumbranceSystem.GetBurden(capacity, player.EncumbranceVal ?? 0);
                var jumpSkill = player.Stamina.Current == 0 ? 0 : player.GetCreatureSkill(Skill.Jump).Current;

                velocityZ = (float)Math.Sqrt(MovementSystem.GetJumpHeight(burden, jumpSkill, extent, 1.0f) * 19.6);

                return true;
            }
        }

        private static bool NoAccount(ref ACE.Database.Models.Auth.Account __result)
        {
            __result = null;

            return false;
        }

        private static bool NoSetting(ref object __result)
        {
            __result = null;

            return false;
        }

        // The server's host object hands a player's collision with the environment to Player.HandleFallingDamage, which tells the session.
        private static bool NoFallingDamage(Player __instance)
        {
            if (__instance is not RigPlayer player)
                return true;

            player.Events.Add("hit the environment");

            return false;
        }

        /// <summary>
        /// The server's Player asks the account database for its account and the shard database for server options. The tests have neither:
        /// a player gets no account, and every option its default. It has no session either, so what would be sent to one is noted instead.
        /// </summary>
        private static void MakePlayersPossible()
        {
            if (playersPatched)
                return;

            var harmony = new Harmony("ace.tests.physics.library.players");

            harmony.Patch(typeof(AuthenticationDatabase).GetMethod(nameof(AuthenticationDatabase.GetAccountById)),
                prefix: new HarmonyMethod(typeof(MovementTests).GetMethod(nameof(NoAccount), BindingFlags.NonPublic | BindingFlags.Static)));

            foreach (var name in new[] { nameof(ShardConfigDatabase.GetBool), nameof(ShardConfigDatabase.GetLong), nameof(ShardConfigDatabase.GetDouble), nameof(ShardConfigDatabase.GetString) })
            {
                harmony.Patch(typeof(ShardConfigDatabase).GetMethod(name),
                    prefix: new HarmonyMethod(typeof(MovementTests).GetMethod(nameof(NoSetting), BindingFlags.NonPublic | BindingFlags.Static)));
            }

            harmony.Patch(typeof(Player).GetMethod(nameof(Player.HandleFallingDamage)),
                prefix: new HarmonyMethod(typeof(MovementTests).GetMethod(nameof(NoFallingDamage), BindingFlags.NonPublic | BindingFlags.Static)));

            playersPatched = true;
        }

        /// <summary>
        /// Players of every status in one place, with creatures among them. Two players pass through each other unless one of them has
        /// the status Free, or both are player killers, or both are player killers lite (retail: CPhysicsObj::FindObjCollisions).
        /// A player and a creature never do.
        /// </summary>
        [TestMethod]
        public void PlayersOfEveryStatus_MoveAsTheServers()
        {
            var inputs = new Inputs(57);

            PlacePlayers(inputs, new[]
            {
                PlayerKillerStatus.PK, PlayerKillerStatus.PK, PlayerKillerStatus.PK, PlayerKillerStatus.PKLite, PlayerKillerStatus.PKLite,
                PlayerKillerStatus.NPK, PlayerKillerStatus.NPK, PlayerKillerStatus.Free,
            }, creatures: 12);

            RunAll(inputs, seconds: 30.0);

            CheckPlayers(statuses: 4);
        }

        /// <summary>
        /// A server with pk_server set: every player is a player killer, so every pair of them collides and the server steps them all.
        /// </summary>
        [TestMethod]
        public void PlayersOfAPkServer_MoveAsTheServers()
        {
            var inputs = new Inputs(58);

            PlacePlayers(inputs, new[] { PlayerKillerStatus.PK }, creatures: 0);

            RunAll(inputs, seconds: 60.0);

            CheckPlayers(statuses: 1);
        }

        private void CheckPlayers(int statuses)
        {
            var byId = actors.ToDictionary(a => a.New.Id);
            var pairs = new SortedDictionary<string, int>();
            var realPlayers = actors.Where(a => a.RealPlayer).ToList();

            foreach (var actor in actors)
            {
                foreach (var hit in actor.Weenie.Events.Where(e => e.StartsWith("hit ", StringComparison.Ordinal) && e != "hit the environment"))
                {
                    var other = byId[Convert.ToUInt32(hit.Substring(4), 16)];

                    if (!actor.RealPlayer && !other.RealPlayer)
                        continue;

                    if (!actor.RealPlayer || !other.RealPlayer)
                    {
                        pairs["a player and a creature"] = pairs.GetValueOrDefault("a player and a creature") + 1;
                        continue;
                    }

                    var a = actor.WorldObject.PlayerKillerStatus;
                    var b = other.WorldObject.PlayerKillerStatus;

                    // the rule itself, which both sides could have wrong alike
                    var collide = a == PlayerKillerStatus.Free || b == PlayerKillerStatus.Free || a == b && (a == PlayerKillerStatus.PK || a == PlayerKillerStatus.PKLite);

                    Assert.IsTrue(collide, $"{actor.What} ran into {other.What}");

                    var pair = a == PlayerKillerStatus.Free || b == PlayerKillerStatus.Free ? "one of them Free" : $"both {StatusName(a)}";

                    pairs[pair] = pairs.GetValueOrDefault(pair) + 1;
                }
            }

            Console.WriteLine($"players: {string.Join(", ", realPlayers.GroupBy(a => a.WorldObject.PlayerKillerStatus).OrderBy(g => g.Key).Select(g => $"{StatusName(g.Key)} {g.Count()}"))}, creatures: {actors.Count - realPlayers.Count}");
            Console.WriteLine($"collisions told to a host: {string.Join(", ", pairs.Select(p => $"{p.Key} {p.Value}"))}");

            Assert.AreEqual(statuses, realPlayers.Select(a => a.WorldObject.PlayerKillerStatus).Distinct().Count());
            Assert.HasCount(statuses == 1 ? 1 : 4, pairs);
            Assert.IsTrue(pairs.Values.All(count => count > 20));

            foreach (var name in new[] { "key state", "position report", "jump", "motion", "MoveToObject", "TurnToObject", "stick" })
                Assert.IsGreaterThan(20, calls.GetValueOrDefault(name), name);

            if (realPlayers.Any(a => !a.FastTick))
                Assert.IsGreaterThan(200, calls.GetValueOrDefault("position report of a client"));
        }

        /// <summary>
        /// Players in the three landblocks with the most buildings: in the rooms, and in a crowd outside a door, with creatures in the crowd.
        /// </summary>
        private void PlacePlayers(Inputs inputs, PlayerKillerStatus[] statuses, int creatures)
        {
            MakePlayersPossible();

            players = true;

            var kinds = creatures > 0 ? ChooseKinds() : null;

            choices[0x09000001] = new MotionChoices(world.Data.PortalDat.ReadFromDat<DatLoader.FileTypes.MotionTable>(0x09000001));

            foreach (var sample in Worlds.Samples().Where(s => s.Buildings > 0).OrderByDescending(s => s.Buildings).Take(3))
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    for (var dy = -1; dy <= 1; dy++)
                        playerBlocks.Add((uint)((int)(sample.Id >> 24) + dx) << 8 | (uint)((int)(sample.Id >> 16 & 0xFF) + dy));
                }

                var landblock = world.GetLandblock(sample.Id);
                var stride = Math.Max(1, sample.Cells / 12);
                Vector3? door = null;

                for (var i = 0; i < sample.Cells; i += stride)
                {
                    var cell = world.GetLandCell((sample.Id & 0xFFFF0000) | (uint)(0x100 + i)) as EnvCell;

                    if (cell == null || cell.CellStructure == null)
                        continue;

                    var middle = cell.Pos.Frame.LocalToGlobal(cell.CellStructure.PhysicsBsp.GetSphere().Center);

                    PlacePlayer(new Position(cell.Id, middle.X, middle.Y, middle.Z, 0, 0, 0, 1), inputs, statuses[inputs.Int(statuses.Length)]);

                    if (cell.SeenOutside)
                        door ??= middle;
                }

                // a crowd outside: near enough to one another to meet all the time. Many of the points are inside a wall
                var near = door ?? new Vector3(96.0f, 96.0f, 0);
                var crowd = actors.Count + 30 + creatures;

                for (var i = 0; i < 150 && actors.Count < crowd; i++)
                {
                    var point = new Vector3(
                        Math.Clamp(near.X + inputs.Plain(-20.0f, 20.0f), 5.0f, 187.0f),
                        Math.Clamp(near.Y + inputs.Plain(-20.0f, 20.0f), 5.0f, 187.0f),
                        0);

                    point.Z = landblock.GetZ(point) + inputs.Plain(0.05f, 1.0f);

                    var heading = inputs.Upright();

                    var location = new Position(LandDefs.GetOutdoorCell(sample.Id, point), point.X, point.Y, point.Z, heading.X, heading.Y, heading.Z, heading.W);

                    if (i < creatures * 2 && i % 2 == 1)
                        Place(location, inputs, kinds);
                    else
                        PlacePlayer(location, inputs, statuses[inputs.Int(statuses.Length)]);
                }
            }
        }

        private void PlacePlayer(Position location, Inputs inputs, PlayerKillerStatus status)
        {
            const uint setup = 0x02000001;
            const uint motionTable = 0x09000001;

            var guid = nextPlayerGuid++;

            // the human of the world database (weenie 1), with skills and a pack of its own
            var weenie = new Weenie
            {
                WeenieClassId = 1,
                ClassName = "human",
                WeenieType = WeenieType.Creature,
                PropertiesDID = new Dictionary<PropertyDataId, uint> { [PropertyDataId.Setup] = setup, [PropertyDataId.MotionTable] = motionTable, [PropertyDataId.CombatTable] = 0x30000000 },
                PropertiesInt = new Dictionary<PropertyInt, int>
                {
                    [PropertyInt.PhysicsState] = (int)(PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide),
                    [PropertyInt.ItemType] = (int)ItemType.Creature,
                    [PropertyInt.CreatureType] = (int)CreatureType.Human,
                    [PropertyInt.PlayerKillerStatus] = (int)status,
                    [PropertyInt.EncumbranceVal] = inputs.Int(6000),
                },
                PropertiesFloat = new Dictionary<PropertyFloat, double> { [PropertyFloat.DefaultScale] = 1.0 },
                PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "rig player" },
                PropertiesBool = new Dictionary<PropertyBool, bool>(),
                PropertiesSkill = new Dictionary<Skill, PropertiesSkill>
                {
                    [Skill.Run] = new PropertiesSkill { InitLevel = (uint)inputs.Int(300), SAC = SkillAdvancementClass.Specialized },
                    [Skill.Jump] = new PropertiesSkill { InitLevel = (uint)inputs.Int(300), SAC = SkillAdvancementClass.Trained },
                },
                PropertiesAttribute = new Dictionary<PropertyAttribute, PropertiesAttribute>(),
                PropertiesAttribute2nd = new Dictionary<PropertyAttribute2nd, PropertiesAttribute2nd>
                {
                    [PropertyAttribute2nd.MaxHealth] = new PropertiesAttribute2nd { CurrentLevel = 100 },
                    [PropertyAttribute2nd.MaxStamina] = new PropertiesAttribute2nd { CurrentLevel = 100 },
                    [PropertyAttribute2nd.MaxMana] = new PropertiesAttribute2nd { CurrentLevel = 100 },
                },
            };

            foreach (var attribute in new[] { PropertyAttribute.Strength, PropertyAttribute.Endurance, PropertyAttribute.Quickness, PropertyAttribute.Coordination, PropertyAttribute.Focus, PropertyAttribute.Self })
                weenie.PropertiesAttribute[attribute] = new PropertiesAttribute { InitLevel = (uint)(10 + inputs.Int(90)) };

            var actor = new Actor
            {
                Role = Role.Player,
                What = $"{StatusName(status)} player {guid:X8}",
                Motions = choices[motionTable],
                RealPlayer = true,
                FastTick = status == PlayerKillerStatus.PK || status == PlayerKillerStatus.PKLite,
            };

            var player = new RigPlayer(weenie, new ObjectGuid(guid));

            actor.OldEvents = player.Events;

            WorldObject.AdjustDungeon(location);

            player.Location = new Position(location);
            player.InitPhysicsObj();

            // a player is made hidden and without collisions. It is as below once it is in the world: Player.OnTeleportComplete
            player.ReportCollisions = true;
            player.IgnoreCollisions = false;
            player.Hidden = false;

            var old = player.PhysicsObj;

            SameBits.Assert(actor.FastTick, player.FastTick, actor.What + ": the server steps its physics");
            SameBits.Assert(true, old.IsPlayer && old.WeenieObj.IsPlayer, actor.What + " is a player to the server's physics");

            var obj = new PhysicsObj(world);

            actor.Weenie = new PlayerWeenie(guid, player)
            {
                Kind = player.CreatureType,
                Pk = old.WeenieObj.PlayerKillerStatus,
                Obj = obj,
            };

            SameBits.Assert(old.WeenieObj.IsPK(), actor.Weenie.IsPK, actor.What + " is a player killer");
            SameBits.Assert(old.WeenieObj.IsPKLite(), actor.Weenie.IsPKLite, actor.What + " is a player killer lite");
            SameBits.Assert(old.WeenieObj.IsImpenetrable(), actor.Weenie.IsImpenetrable, actor.What + " cannot be passed through");

            foreach (var extent in new[] { 0.0f, 0.3f, 1.0f })
            {
                var expected = old.WeenieObj.InqJumpVelocity(extent, out var oldVelocity);
                var actual = actor.Weenie.InqJumpVelocity(extent, out var velocity);

                SameBits.Assert(expected, actual, $"{actor.What} has a jump velocity at {extent}");
                SameBits.Assert(oldVelocity, velocity, $"{actor.What} jump velocity at {extent}");
            }

            obj.MakeAnimObject(setup, true);
            obj.SetObjectId(guid);
            obj.SetWeenieObj(actor.Weenie);
            obj.SetMotionTableId(motionTable);
            obj.SetScaleStatic(1.0f);
            obj.State = old.State;

            SameObjects.Assert(old, obj, actor.What + " when made");
            SameMovement.Assert(old, obj, actor.What + " when made");

            var oldPlaced = player.AddPhysicsObj() && player.PhysicsObj != null && player.PhysicsObj.CurCell != null;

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

            actor.WorldObject = player;
            actor.Old = player.PhysicsObj;
            actor.New = obj;

            AssertSame(actor, "when placed");

            actors.Add(actor);
        }

        // Free is the same number as Baelzharon
        private static string StatusName(PlayerKillerStatus status)
        {
            return status == PlayerKillerStatus.Free ? "Free" : status.ToString();
        }

        /// <summary>
        /// Player.UpdateObjectPhysics: the server updates the physics object of a player killer while it moves or animates,
        /// and of any player while it has a velocity.
        /// </summary>
        private bool OldDue(Actor actor)
        {
            return !actor.RealPlayer || actor.FastTick && actor.Old.IsMovingOrAnimating || actor.Old.Velocity != Vector3.Zero;
        }

        private bool NewDue(Actor actor)
        {
            return !actor.RealPlayer || actor.FastTick && actor.New.IsMovingOrAnimating || actor.New.Velocity != Vector3.Zero;
        }

        /// <summary>
        /// The place as a client reports it: the cell that holds the point, and the origin within that cell's landblock.
        /// A report that names another cell than the point's is tried with creatures (Put).
        /// </summary>
        /// <returns>False when the place is off the map.</returns>
        private bool AsAClientSaysIt(ref WorldPosition pos)
        {
            var outside = new WorldPosition((pos.Cell & 0xFFFF0000) | 1, pos.Frame);

            if (!LandDefs.AdjustToOutside(ref outside))
                return false;

            var room = world.GetLandblock(outside.Cell | 0xFFFF).FindEnvCell(outside.Frame.Origin);

            pos = outside;

            if (room != 0)
                pos.Cell = room;

            return true;
        }

        /// <summary>
        /// What a player's client makes the server do: mostly the keys, then where the client says it is, jumps, attacks and spells.
        /// </summary>
        private void DecideAsAPlayer(Actor actor, Inputs inputs)
        {
            var old = actor.Old;
            var obj = actor.New;

            Assert.Contains(obj.Position.Cell >> 16, playerBlocks, actor.What + " left the landblocks whose neighbours the test names");

            if (!actor.FastTick)
            {
                DecideAsAPlayerItsClientMoves(actor, inputs);
                return;
            }

            switch (inputs.Int(24))
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
                case 8:
                case 9:
                {
                    // as Player.OnMoveToState_ServerMethod: the keys as the client sent them
                    var forward = inputs.Chance(4) ? (uint)MotionCommand.Ready : inputs.Chance(6) ? (uint)MotionCommand.WalkBackwards : (uint)MotionCommand.WalkForward;
                    var sidestep = inputs.Chance(4) ? (inputs.Chance(2) ? (uint)MotionCommand.SideStepRight : (uint)MotionCommand.SideStepLeft) : 0;
                    var turn = inputs.Chance(3) ? (inputs.Chance(2) ? (uint)MotionCommand.TurnRight : (uint)MotionCommand.TurnLeft) : 0;
                    var holdKey = inputs.Chance(6) ? HoldKey.None : HoldKey.Run;
                    var style = obj.MovementManager.MotionInterpreter.RawState.CurrentStyle;

                    WakeUp(actor);

                    Both(actor, "key state",
                        () =>
                        {
                            var interp = old.get_minterp();
                            var raw = interp.RawState;

                            raw.CurrentHoldKey = holdKey;
                            raw.CurrentStyle = style;
                            raw.ForwardCommand = forward;
                            raw.ForwardHoldKey = HoldKey.Invalid;
                            raw.ForwardSpeed = 1.0f;
                            raw.SideStepCommand = sidestep;
                            raw.SideStepHoldKey = HoldKey.Invalid;
                            raw.SideStepSpeed = 1.0f;
                            raw.TurnCommand = turn;
                            raw.TurnHoldKey = HoldKey.Invalid;
                            raw.TurnSpeed = 1.0f;

                            interp.apply_raw_movement(true, interp.motion_allows_jump(interp.InterpretedState.ForwardCommand) == WeenieError.None);
                        },
                        () =>
                        {
                            var interp = obj.GetMotionInterp();
                            var raw = interp.RawState;

                            raw.CurrentHoldKey = holdKey;
                            raw.CurrentStyle = style;
                            raw.ForwardCommand = forward;
                            raw.ForwardHoldKey = HoldKey.Invalid;
                            raw.ForwardSpeed = 1.0f;
                            raw.SideStepCommand = sidestep;
                            raw.SideStepHoldKey = HoldKey.Invalid;
                            raw.SideStepSpeed = 1.0f;
                            raw.TurnCommand = turn;
                            raw.TurnHoldKey = HoldKey.Invalid;
                            raw.TurnSpeed = 1.0f;

                            interp.ApplyRawMovement(true, MotionInterp.MotionAllowsJump(interp.InterpretedState.ForwardCommand) == WeenieError.None);
                        });

                    actor.Patience = inputs.Plain(0.1f, 1.5f);
                    break;
                }

                case 10:
                case 11:
                case 12:
                case 13:
                {
                    // as Player.UpdatePlayerPosition for a player killer: where the client says it is, which is near where the server has it
                    var pos = obj.Position;
                    var length = inputs.Chance(10) ? inputs.Plain(1.0f, 4.0f) : inputs.Plain(0.0f, 0.4f);
                    var angle = inputs.Plain(0.0f, MathF.Tau);

                    pos.Frame.Origin += new Vector3(MathF.Cos(angle) * length, MathF.Sin(angle) * length, 0);

                    if (inputs.Chance(3))
                        pos.Frame.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle);

                    if (!AsAClientSaysIt(ref pos))
                        break;

                    // the client also says whether it stands on the ground: GameActionAutonomousPosition
                    ((Player)actor.WorldObject).LastContact = !inputs.Chance(3);

                    var blockCell = obj.Position.Cell;
                    var oldCell = OldLScape.get_landcell(pos.Cell);
                    var cell = world.GetLandCell(pos.Cell);
                    var expected = false;
                    var actual = false;

                    Both(actor, "position report",
                        () =>
                        {
                            old.set_request_pos(pos.Frame.Origin, pos.Frame.Orientation, oldCell, blockCell);
                            expected = old.update_object_server_new();
                        },
                        () =>
                        {
                            obj.SetRequestPos(pos.Frame.Origin, pos.Frame.Orientation, cell, blockCell);
                            actual = obj.UpdateObjectServerNew();
                        });

                    SameBits.Assert(expected, actual, $"{actor.What} position report at {now:R} reached the place");
                    break;
                }

                case 14:
                case 15:
                {
                    // as Player.HandleActionJump for a player killer: the velocity is the client's
                    var velocity = new Vector3(0, inputs.Chance(3) ? 0 : inputs.Plain(1.0f, 5.0f), inputs.Plain(3.0f, 9.0f));

                    Both(actor, "jump",
                        () =>
                        {
                            if (!old.IsMovingOrAnimating)
                                old.UpdateTime = now;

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
                            if (!obj.IsMovingOrAnimating)
                                obj.UpdateTime = now;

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

                case 16:
                case 17:
                case 18:
                {
                    // as WorldObject.ApplyPhysicsMotion: an attack or a cast of the stance, or a change of stance
                    var change = inputs.Chance(4);
                    var style = change ? actor.Motions.Styles[inputs.Int(actor.Motions.Styles.Length)] : obj.MovementManager.MotionInterpreter.InterpretedState.CurrentStyle;
                    var motion = change ? (uint)MotionCommand.Ready : actor.Motions.CycleOf(inputs, style);
                    var speed = change ? 1.0f : inputs.Plain(0.8f, 2.0f);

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
                            var allowJump = MotionInterp.MotionAllowsJump(interp.InterpretedState.ForwardCommand) == WeenieError.None;

                            raw.CurrentStyle = style;
                            raw.ForwardCommand = motion;
                            raw.ForwardSpeed = speed;

                            if (!obj.IsMovingOrAnimating)
                                obj.UpdateTime = now;

                            interp.ApplyRawMovement(true, allowJump);
                        });
                    break;
                }

                case 19:
                case 20:
                {
                    // as Player.CreateMoveToChain2: to its target, to attack or to use it
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    var p = new MovementParameters { DistanceToObject = 0.6f };

                    if (obj.Position.Distance(other.New.Position) >= p.WalkRunThreshold / 2.0f)
                        p.CanRun = false;

                    Both(actor, "MoveToObject",
                        () =>
                        {
                            if (!old.IsMovingOrAnimating)
                                old.UpdateTime = now;

                            old.MoveToObject(other.Old, Old(p));
                            old.update_object();
                        },
                        () =>
                        {
                            if (!obj.IsMovingOrAnimating)
                                obj.UpdateTime = now;

                            obj.MoveToObject(other.New, p);
                            obj.UpdateObject();
                        });

                    actor.Patience = inputs.Plain(1.0f, 4.0f);
                    break;
                }

                case 21:
                case 22:
                {
                    // as Player.CreateTurnToChain2: to its target, before a spell or a missile
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    var p = new MovementParameters { StopCompletely = inputs.Chance(2) };
                    var alwaysTurn = inputs.Chance(2);

                    Both(actor, "TurnToObject",
                        () =>
                        {
                            if (!old.IsMovingOrAnimating)
                                old.UpdateTime = now;

                            old.MovementManager.MoveToManager.AlwaysTurn = alwaysTurn;
                            old.TurnToObject(other.Old, Old(p));
                            old.update_object();
                            old.MovementManager.MoveToManager.AlwaysTurn = false;
                        },
                        () =>
                        {
                            if (!obj.IsMovingOrAnimating)
                                obj.UpdateTime = now;

                            obj.MovementManager.MoveToManager.AlwaysTurn = alwaysTurn;
                            obj.TurnToObject(other.New, p);
                            obj.UpdateObject();
                            obj.MovementManager.MoveToManager.AlwaysTurn = false;
                        });

                    actor.Patience = inputs.Plain(0.5f, 2.0f);
                    break;
                }

                case 23:
                {
                    // as Player.DoSwingMotion for a player killer: it stays beside the one it strikes
                    var other = OtherOf(actor, inputs);

                    if (other == null)
                        break;

                    Both(actor, "stick", () => old.stick_to_object(other.Old.ID), () => obj.StickToObject(other.New.Id));

                    AssertSame(other, $"after it was stuck to at {now:R}");
                    break;
                }
            }
        }

        /// <summary>
        /// A player that is no player killer. Its client moves it: the server takes it to where the client says it is,
        /// and steps it only while it has a velocity, which a jump gives it.
        /// </summary>
        private void DecideAsAPlayerItsClientMoves(Actor actor, Inputs inputs)
        {
            var old = actor.Old;
            var obj = actor.New;

            if (inputs.Chance(8))
            {
                // as Player.HandleActionJump
                var velocity = new Vector3(0, inputs.Chance(3) ? 0 : inputs.Plain(1.0f, 5.0f), inputs.Plain(3.0f, 9.0f));

                Both(actor, "jump",
                    () =>
                    {
                        old.UpdateTime = now;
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
                        obj.UpdateTime = now;
                        obj.TransientState &= ~(TransientStateFlags.Contact | TransientStateFlags.WaterContact);
                        obj.CalcAcceleration();
                        obj.SetOnWalkable(false);
                        obj.SetLocalVelocity(velocity, false);
                        obj.RemoveLinkAnimations();
                        obj.MovementManager.MotionInterpreter.PendingMotions.Clear();
                        obj.IsAnimating = false;
                    });

                return;
            }

            // as Player.UpdatePlayerPosition: a step of a walk, now and then a long one, now and then into the air or under the ground
            var pos = obj.Position;
            var length = inputs.Chance(8) ? inputs.Plain(1.5f, 5.0f) : inputs.Plain(0.0f, 1.5f);
            var angle = inputs.Plain(0.0f, MathF.Tau);

            pos.Frame.Origin += new Vector3(MathF.Cos(angle) * length, MathF.Sin(angle) * length, inputs.Chance(6) ? inputs.Plain(-0.5f, 1.5f) : 0);

            if (inputs.Chance(3))
                pos.Frame.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle);

            if (!AsAClientSaysIt(ref pos))
                return;

            // the server's player keeps whether its client says it stands on the ground, and the physics puts it on the ground if so
            ((Player)actor.WorldObject).LastContact = !inputs.Chance(3);

            var blockCell = obj.Position.Cell;
            var oldCell = OldLScape.get_landcell(pos.Cell);
            var cell = world.GetLandCell(pos.Cell);
            var expected = false;
            var actual = false;

            Both(actor, "position report of a client",
                () =>
                {
                    old.set_request_pos(pos.Frame.Origin, pos.Frame.Orientation, oldCell, blockCell);
                    expected = old.update_object_server();
                },
                () =>
                {
                    obj.SetRequestPos(pos.Frame.Origin, pos.Frame.Orientation, cell, blockCell);
                    actual = obj.UpdateObjectServer();
                });

            SameBits.Assert(expected, actual, $"{actor.What} position report of a client at {now:R} reached the place");

            actor.Patience = inputs.Plain(0.05f, 0.4f);
        }
    }
}
