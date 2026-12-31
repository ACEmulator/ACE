using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using AnimationHook = global::ACE.DatLoader.Entity.AnimationHook;
using MovementParameters = global::ACE.Physics.Common.MovementParameters;
using InterpretedMotionState = global::ACE.Physics.Common.InterpretedMotionState;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using TransientStateFlags = global::ACE.Physics.Common.TransientStateFlags;
using WeenieObject = global::ACE.Physics.Common.WeenieObject;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library in a client's world: objects follow what a server says about them.<para />
    /// There is nothing to compare with. The code is written from the retail client, and these tests show that it does what that code
    /// is read to do: they cannot show that the reading is right.
    /// </summary>
    [TestClass]
    public class ClientRoleTests
    {
        private const uint NonCombat = (uint)MotionCommand.NonCombat;
        private const uint HandCombat = (uint)MotionCommand.HandCombat;
        private const float East = 90.0f;

        private ClientRig rig;
        private PhysicsWorld world;

        private sealed class Creature : WeenieObject
        {
            public int MovesCompleted;

            public override bool IsCreature => true;

            public override void OnMoveComplete(WeenieError status)
            {
                MovesCompleted++;
            }
        }

        [TestInitialize]
        public void SetUp()
        {
            rig = new ClientRig(800_000_000.0, 0x80030100);
            world = rig.World;
        }

        [TestCleanup]
        public void TearDown()
        {
            // without the dat files SetUp ends before there is a rig
            rig?.Dispose();
        }

        [TestMethod]
        public void TheWorldIsAClients()
        {
            Assert.AreEqual(PhysicsRole.Client, world.Role);
            Assert.IsFalse(world.IsServer);
            Assert.IsTrue(Worlds.Require().IsServer);
        }

        [TestMethod]
        public void AnObjectIsSteppedAsTheRetailClientStepsIt()
        {
            var obj = PlaceOne(96.0f);

            Step(obj, 0.05);

            Assert.AreEqual(now, obj.UpdateTime);

            // no time to speak of: nothing happens and the time is dropped
            Assert.IsFalse(Step(obj, 0.0001));
            Assert.AreEqual(now, obj.UpdateTime);

            // less than a thirtieth of a second is a step all the same: it is the client's loop that waits, not the object
            Assert.IsTrue(Step(obj, 0.02));
            Assert.AreEqual(now, obj.UpdateTime);

            // longer than the longest step: steps of that length, and the rest when it is long enough
            Assert.IsTrue(Step(obj, 0.25));
            Assert.AreEqual(now, obj.UpdateTime, 1e-6);

            // a rest that is too short waits for the next update
            Assert.IsTrue(Step(obj, 0.22));
            Assert.AreEqual(now - 0.02, obj.UpdateTime, 1e-6);

            // too long to catch up with
            Assert.IsFalse(Step(obj, 2.5));
            Assert.AreEqual(now, obj.UpdateTime);
        }

        [TestMethod]
        public void ObjectsFarFromThePlayerRest()
        {
            var player = PlaceOne(30.0f);
            var far = PlaceOne(160.0f);
            var near = PlaceOne(60.0f);

            world.PlayerObject = player;

            Step(far, 0.05);
            Step(near, 0.05);

            Assert.AreEqual(130.0f, far.PlayerDistance, 2.0f);
            Assert.AreEqual(30.0f, near.PlayerDistance, 2.0f);
            Assert.IsFalse(far.IsActive(), "an object far from the player is active");
            Assert.IsTrue(near.IsActive(), "an object near the player rests");

            // the player comes closer
            var closer = player.Position;

            closer.Frame.Origin.X += 60.0f;
            closer.Frame.Origin.Z = world.GetLandblock(closer.Cell | 0xFFFF).GetZ(closer.Frame.Origin) + 0.05f;

            Assert.AreEqual(SetPositionError.OK, player.SetPositionSimple(closer, true));

            Step(far, 0.05);

            Assert.AreEqual(70.0f, far.PlayerDistance, 3.0f);
            Assert.IsTrue(far.IsActive(), "an object the player came close to still rests");
        }

        [TestMethod]
        public void AnObjectNearThePlayerWalksToWhereTheServerHasIt()
        {
            var player = PlaceOne(90.0f);
            var obj = PlaceOne(96.0f);

            world.PlayerObject = player;

            Step(obj, 0.05);

            var goal = Ahead(obj, 3.0f);

            Assert.IsTrue(obj.MoveOrTeleport(goal, 0, contact: true));
            Assert.IsTrue(obj.IsInterpolating(), "it is not walked there");
            Assert.IsGreaterThan(2.0f, obj.Position.Distance(goal));

            Simulate(obj, 4.0);

            Assert.IsFalse(obj.IsInterpolating());
            Assert.IsLessThan(0.3f, obj.Position.Distance(goal));
        }

        [TestMethod]
        public void AnObjectFarFromThePlayerIsPutWhereTheServerHasIt()
        {
            var player = PlaceOne(30.0f);
            var obj = PlaceOne(150.0f);

            world.PlayerObject = player;

            Step(obj, 0.05);

            var goal = Ahead(obj, 3.0f);

            Assert.IsTrue(obj.MoveOrTeleport(goal, 0, contact: true));
            Assert.IsFalse(obj.IsInterpolating());
            Assert.IsLessThan(0.3f, obj.Position.Distance(goal));

            // an object in the air is left to fall by itself
            var next = Ahead(obj, 3.0f);

            Assert.IsFalse(obj.MoveOrTeleport(next, 0, contact: false));
            Assert.IsLessThan(0.3f, obj.Position.Distance(goal));
        }

        [TestMethod]
        public void ATeleportIsFollowedOnce()
        {
            var obj = PlaceOne(60.0f);
            var goal = Ahead(obj, 40.0f);

            // the server's count of teleports has gone up: the object is there at once, on the ground or not
            Assert.IsTrue(obj.MoveOrTeleport(goal, 1, contact: false));
            Assert.IsLessThan(0.5f, obj.Position.Distance(goal));
            Assert.AreEqual(1, obj.UpdateTimes[(int)PhysicsTimeStamp.Teleport]);

            // a position from before the teleport comes late: it is not used
            var stale = Ahead(obj, 10.0f);

            Assert.IsFalse(obj.MoveOrTeleport(stale, 0, contact: true));
            Assert.IsLessThan(0.5f, obj.Position.Distance(goal));

            // the counter is 16 bits wide and wraps around
            obj.UpdateTimes[(int)PhysicsTimeStamp.Teleport] = 0xFFFE;

            Assert.IsTrue(obj.MoveOrTeleport(stale, 2, contact: false));
            Assert.AreEqual(2, obj.UpdateTimes[(int)PhysicsTimeStamp.Teleport]);
        }

        [TestMethod]
        public void AHiddenObjectCollidesWithNothing()
        {
            var obj = PlaceOne(96.0f);
            var state = obj.State;

            Assert.AreNotEqual((PhysicsState)0, state & PhysicsState.ReportCollisions);

            Assert.IsTrue(obj.SetState(state | PhysicsState.Hidden, false));

            Assert.AreEqual((state | PhysicsState.Hidden | PhysicsState.IgnoreCollisions) & ~PhysicsState.ReportCollisions, obj.State);

            Assert.IsTrue(obj.SetState(state, false));

            Assert.AreEqual(state, obj.State);

            // a state without a change of what is hidden is taken as it is
            Assert.IsTrue(obj.SetState(state | PhysicsState.Ethereal, false));

            Assert.AreEqual(state | PhysicsState.Ethereal, obj.State);
        }

        [TestMethod]
        public void AnObjectGoesWhereTheServerSendsIt()
        {
            var obj = PlaceOne(96.0f, out var weenie);
            var goal = Ahead(obj, 6.0f);

            obj.ApplyMoveToPosition(NonCombat, goal, new MovementParameters(), 1.0f);

            Assert.IsTrue(obj.IsMovingTo(), "no move was started");

            Simulate(obj, 12.0);

            Assert.IsFalse(obj.IsMovingTo(), "the move did not end");
            Assert.IsLessThan(1.0f, obj.Position.Distance(goal));

            // the retail client tells nobody that a move has ended
            Assert.AreEqual(0, weenie.MovesCompleted);
        }

        /// <summary>
        /// The flags are those that retail servers sent (captures of 2017): a creature that goes to a place may walk and run, and one that
        /// chases a player may only charge.
        /// </summary>
        [TestMethod]
        [DataRow(MovementParams.CanWalk | MovementParams.CanRun, MotionCommand.WalkForward)]
        [DataRow(MovementParams.CanCharge, MotionCommand.RunForward)]
        public void AnObjectNearItsGoalWalksUnlessItCharges(MovementParams gaits, MotionCommand expected)
        {
            var obj = PlaceOne(96.0f, East);
            var movementParams = new MovementParameters();

            movementParams.Flags &= ~(MovementParams.CanWalk | MovementParams.CanRun);
            movementParams.Flags |= gaits;

            obj.ApplyMoveToPosition(NonCombat, Ahead(obj, 10.0f), movementParams, 1.0f);

            Simulate(obj, 1.0);

            Assert.IsTrue(obj.IsMovingTo(), "the move is not under way");
            Assert.AreEqual((uint)expected, obj.MovementManager.MotionInterpreter.InterpretedState.ForwardCommand);
        }

        [TestMethod]
        public void AnObjectGoesToWhereTheServerLastHadAnObjectItDoesNotKnow()
        {
            var obj = PlaceOne(96.0f);
            var goal = Ahead(obj, 5.0f);

            obj.ApplyMoveToObject(NonCombat, 0x7FFFFFF0, goal, new MovementParameters(), 1.0f);

            Assert.IsTrue(obj.IsMovingTo(), "no move was started");

            Simulate(obj, 12.0);

            Assert.IsFalse(obj.IsMovingTo(), "the move did not end");
            Assert.IsLessThan(1.0f, obj.Position.Distance(goal));
        }

        [TestMethod]
        public void AnObjectGoesToAnotherAsTheServerSays()
        {
            var obj = PlaceOne(96.0f);
            var other = PlaceOne(102.0f);

            obj.ApplyMoveToObject(NonCombat, other.Id, other.Position, new MovementParameters(), 1.0f);

            Assert.IsTrue(obj.IsMovingTo(), "no move was started");

            SimulateAll(12.0);

            Assert.IsFalse(obj.IsMovingTo(), "the move did not end");
            Assert.IsLessThan(2.0f, obj.Position.Distance(other.Position));
        }

        [TestMethod]
        public void AnObjectTurnsAsTheServerSays()
        {
            var obj = PlaceOne(96.0f);

            var movementParams = new MovementParameters { DesiredHeading = 120.0f };

            obj.ApplyTurnToHeading(NonCombat, movementParams);

            Simulate(obj, 6.0);

            Assert.IsFalse(obj.IsMovingTo(), "the turn did not end");
            Assert.AreEqual(120.0f, obj.GetHeading(), 0.5f);

            // to an object it does not know: the heading the server gave
            obj.ApplyTurnToObject(NonCombat, 0x7FFFFFF1, 250.0f, new MovementParameters());

            Simulate(obj, 6.0);

            Assert.IsFalse(obj.IsMovingTo(), "the second turn did not end");
            Assert.AreEqual(250.0f, obj.GetHeading(), 0.5f);
        }

        [TestMethod]
        public void AnObjectDoesWhatTheServerSaysItDoes()
        {
            var obj = PlaceOne(96.0f, East);
            var start = obj.Position;

            obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState { ForwardCommand = (uint)MotionCommand.WalkForward }, 0, false);

            Simulate(obj, 2.0);

            var walked = obj.Position.Distance(start);

            Assert.IsGreaterThan(2.0f, walked, "it did not walk");

            obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState(), 0, false);

            Simulate(obj, 1.0);

            var stopped = obj.Position;

            Simulate(obj, 1.0);

            Assert.IsLessThan(0.05f, obj.Position.Distance(stopped), "it did not stop");
        }

        [TestMethod]
        public void AHostIsToldWhatTheAnimationFramesAskFor()
        {
            var obj = PlaceOne(96.0f, East);
            var told = new List<AnimationHook>();

            world.AnimationHookSink = (teller, hook) =>
            {
                Assert.AreSame(obj, teller, "the only object that plays an animation");
                told.Add(hook);
            };

            try
            {
                obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState { ForwardCommand = (uint)MotionCommand.WalkForward }, 0, false);

                Simulate(obj, 3.0);

                Console.WriteLine($"three seconds of walking: {string.Join(", ", told.GroupBy(hook => hook.HookType).Select(kinds => $"{kinds.Count()} {kinds.Key}"))}");

                Assert.IsGreaterThan(3, told.Count, "three seconds of walking asked for nothing");
                Assert.IsFalse(told.Any(hook => hook.HookType == AnimationHookType.AnimationDone), "the end of an animation is the physics' own");

                // each once, in the order they were asked for
                var first = new AnimationHook();
                var second = new AnimationHook();

                told.Clear();

                obj.AddAnimHook(first);
                obj.AddAnimHook(second);

                Assert.IsTrue(Step(obj, ClientRig.Tick), "the object was not updated");

                Assert.IsGreaterThanOrEqualTo(2, told.Count);
                Assert.AreSame(first, told[0]);
                Assert.AreSame(second, told[1]);
                Assert.AreEqual(2, told.Count(hook => ReferenceEquals(hook, first) || ReferenceEquals(hook, second)));
            }
            finally
            {
                world.AnimationHookSink = null;
            }

            // without a listener they are not kept for a later one
            told.Clear();

            Simulate(obj, 1.0);

            Assert.AreEqual(0, told.Count);
            Assert.AreEqual(0, obj.AnimHooks.Count);
        }

        [TestMethod]
        public void AWorldThatDrawsKeepsEveryPartWhereTheAnimationHasIt()
        {
            var obj = PlaceOne(96.0f, East);

            Assert.IsFalse(obj.PartArray.HasPhysicsBsp(), "a human is run into by its spheres, not by its parts");

            // without the switch only the parts that can be run into are moved: these stay where the walk began
            obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState { ForwardCommand = (uint)MotionCommand.WalkForward }, 0, false);

            Simulate(obj, 3.0);

            Assert.IsGreaterThan(2.0f, FarthestPart(obj), "the parts went with the object");

            world.UpdateAllParts = true;

            try
            {
                var lastPart = obj.PartArray.Parts[obj.PartArray.NumParts - 1];
                var poses = new HashSet<Vector3>();

                for (var frame = 0; frame < 120; frame++)
                {
                    Simulate(obj, ClientRig.Tick);

                    AssertPartsAreWhereTheAnimationHasThem(obj);

                    poses.Add(lastPart.Pos.Frame.Origin - obj.Position.Frame.Origin);
                }

                Assert.IsLessThan(1.5f, FarthestPart(obj), "a part was left behind");
                Assert.IsGreaterThan(10, poses.Count, "the walk does not show in the parts");

                // on the spot the parts turn with the object
                var facing = obj.PartArray.Parts[0].Pos.Frame.Orientation;

                obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState { TurnCommand = (uint)MotionCommand.TurnRight }, 0, false);

                for (var frame = 0; frame < 60; frame++)
                {
                    Simulate(obj, ClientRig.Tick);

                    AssertPartsAreWhereTheAnimationHasThem(obj);
                }

                Assert.AreNotEqual(facing, obj.PartArray.Parts[0].Pos.Frame.Orientation, "the parts did not turn");
            }
            finally
            {
                world.UpdateAllParts = false;
            }
        }

        // how far along the ground the farthest part is from its object
        private static float FarthestPart(PhysicsObj obj)
        {
            var farthest = 0.0f;

            for (var i = 0; i < obj.PartArray.NumParts; i++)
            {
                var offset = obj.PartArray.Parts[i].Pos.Frame.Origin - obj.Position.Frame.Origin;

                farthest = Math.Max(farthest, new Vector2(offset.X, offset.Y).Length());
            }

            return farthest;
        }

        private static void AssertPartsAreWhereTheAnimationHasThem(PhysicsObj obj)
        {
            var animFrame = obj.PartArray.Sequence.GetCurrAnimFrame();

            Assert.IsNotNull(animFrame);

            for (var i = 0; i < Math.Min(obj.PartArray.NumParts, animFrame.Frames.Count); i++)
            {
                var expected = WorldFrame.Combine(obj.Position.Frame, animFrame.Frames[i].ToWorldFrame(), obj.PartArray.Scale);
                var part = obj.PartArray.Parts[i].Pos.Frame;

                Assert.AreEqual(expected.Origin, part.Origin, $"part {i}");
                Assert.AreEqual(expected.Orientation, part.Orientation, $"part {i}");
            }
        }

        [TestMethod]
        public void ASetupsOwnAnimationPlaysAtThirtyFramesASecond()
        {
            var below = rig.Place(96.0f);
            var server = new PhysicsWorld(DatFiles.Require()) { CurrentTime = rig.Now };
            var played = 0;

            foreach (var setupId in SetupsWithAnAnimationOfTheirOwn().Take(12))
            {
                var obj = Hang(world, setupId, 0x80031000 + (uint)played, below);
                var serverObj = Hang(server, setupId, 0x80032000 + (uint)played, below);

                try
                {
                    var sequence = obj.PartArray.Sequence;
                    var animation = sequence.CurrAnim.Value;
                    var frames = animation.HighFrame - animation.LowFrame + 1;
                    var first = sequence.FrameNumber;
                    var entered = obj.UpdateTime;

                    rig.Simulate(0.5);

                    var elapsed = obj.UpdateTime - entered;

                    Assert.IsGreaterThan(0.4, elapsed, $"setup {setupId:X8} was not updated");

                    // the animation goes round: after its last frame comes its first
                    var expected = animation.LowFrame + (first - animation.LowFrame + 30.0 * elapsed) % frames;

                    Assert.AreEqual(expected, sequence.FrameNumber, 0.01, $"setup {setupId:X8}, an animation of {frames} frames");

                    // a server's world has the animation and it stands still, as in today's server
                    var serverSequence = serverObj.PartArray.Sequence;
                    var serverFirst = serverSequence.FrameNumber;

                    for (var i = 0; i < 15; i++)
                    {
                        server.CurrentTime += ClientRig.Tick * 2;
                        serverObj.UpdateObject();
                    }

                    Assert.IsGreaterThan(0.4, serverObj.UpdateTime - entered, $"setup {setupId:X8} was not updated in the server's world");
                    Assert.AreEqual(serverFirst, serverSequence.FrameNumber, $"setup {setupId:X8} in a server's world");
                }
                finally
                {
                    obj.DestroyObject();
                    serverObj.DestroyObject();
                }

                played++;
            }

            Assert.IsGreaterThan(5, played);
        }

        // an object of a setup in the air above another: nothing holds it and nothing but its animation moves it
        private static PhysicsObj Hang(PhysicsWorld inWorld, uint setupId, uint id, PhysicsObj above)
        {
            var obj = new PhysicsObj(inWorld);

            obj.MakeAnimObject(setupId, true);
            obj.SetObjectId(id);
            obj.State = PhysicsState.Ethereal | PhysicsState.IgnoreCollisions;
            obj.Position.Cell = above.Position.Cell;

            var frame = new WorldFrame(above.Position.Frame.Origin + new Vector3(0, 0, 5.0f), Quaternion.Identity);

            Assert.IsTrue(obj.EnterWorld(new WorldPosition(above.Position.Cell, frame)) && obj.CurCell != null, $"setup {setupId:X8} found no place");

            return obj;
        }

        // setups of the dat with an animation of their own of several frames, and without a motion table that would put another in its place
        private static IEnumerable<uint> SetupsWithAnAnimationOfTheirOwn()
        {
            var portal = global::ACE.DatLoader.DatManager.PortalDat;

            foreach (var id in portal.AllFiles.Keys.Where(key => key >> 24 == 0x02).OrderBy(key => key))
            {
                var setup = portal.ReadFromDat<global::ACE.DatLoader.FileTypes.SetupModel>(id);

                if (setup.DefaultAnimation == 0 || setup.DefaultMotionTable != 0 || !portal.AllFiles.ContainsKey(setup.DefaultAnimation))
                    continue;

                if (portal.ReadFromDat<global::ACE.DatLoader.FileTypes.Animation>(setup.DefaultAnimation).NumFrames >= 4)
                    yield return id;
            }
        }

        [TestMethod]
        public void TheLeashHoldsAnObjectNearWhereTheServerHasIt()
        {
            var obj = PlaceOne(96.0f, East);
            var start = obj.Position;

            // the server's word, then the object walks off by itself
            obj.ConstrainTo(start, 1.0f, 5.0f);

            obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState { ForwardCommand = (uint)MotionCommand.WalkForward }, 0, false);

            Simulate(obj, 30.0);

            var held = obj.Position.Distance(start);

            Assert.IsGreaterThan(1.0f, held, "it could not walk at all");
            Assert.IsLessThan(5.5f, held, "the leash did not hold");
            Assert.IsTrue(obj.IsFullyConstrained());

            // the server's next word is where the object is: it is free to go on
            obj.ConstrainTo(obj.Position, 1.0f, 5.0f);

            Assert.IsFalse(obj.IsFullyConstrained());

            Simulate(obj, 1.0);

            Assert.IsGreaterThan(held + 0.9f, obj.Position.Distance(start), "it did not go on");
        }

        [TestMethod]
        public void TheServersWordOnAMovementIsUsedOnceAndInOrder()
        {
            var player = PlaceOne(90.0f);
            var obj = PlaceOne(96.0f);

            world.PlayerObject = player;

            // a movement of another's player: used, and the object goes by the motions asked of it
            Assert.IsTrue(obj.AcceptMovement(5, 2, autonomous: true));
            Assert.IsTrue(obj.LastMoveWasAutonomous);
            Assert.AreEqual(5, obj.UpdateTimes[(int)PhysicsTimeStamp.Movement]);
            Assert.AreEqual(2, obj.UpdateTimes[(int)PhysicsTimeStamp.ServerControlledMove]);

            // the same word again, or an older one, is not
            Assert.IsFalse(obj.AcceptMovement(5, 2, autonomous: false));
            Assert.IsFalse(obj.AcceptMovement(4, 2, autonomous: false));
            Assert.IsTrue(obj.LastMoveWasAutonomous);

            // nor one from before the server last took control of the object
            Assert.IsFalse(obj.AcceptMovement(6, 1, autonomous: false));
            Assert.AreEqual(6, obj.UpdateTimes[(int)PhysicsTimeStamp.Movement]);
            Assert.AreEqual(2, obj.UpdateTimes[(int)PhysicsTimeStamp.ServerControlledMove]);

            Assert.IsTrue(obj.AcceptMovement(7, 3, autonomous: false));
            Assert.IsFalse(obj.LastMoveWasAutonomous);
            Assert.AreEqual(3, obj.UpdateTimes[(int)PhysicsTimeStamp.ServerControlledMove]);

            // the counts are 16 bits wide and wrap around
            obj.UpdateTimes[(int)PhysicsTimeStamp.Movement] = 0xFFFE;

            Assert.IsTrue(obj.AcceptMovement(1, 3, autonomous: false));

            // the player's own movement comes back from the server: it is not used, though the counts are kept
            player.LastMoveWasAutonomous = false;

            Assert.IsFalse(player.AcceptMovement(1, 1, autonomous: true));
            Assert.IsFalse(player.LastMoveWasAutonomous);
            Assert.AreEqual(1, player.UpdateTimes[(int)PhysicsTimeStamp.Movement]);
            Assert.AreEqual(1, player.UpdateTimes[(int)PhysicsTimeStamp.ServerControlledMove]);

            // a movement the server makes the player do is
            player.LastMoveWasAutonomous = true;

            Assert.IsTrue(player.AcceptMovement(2, 1, autonomous: false));
            Assert.IsFalse(player.LastMoveWasAutonomous);
        }

        [TestMethod]
        public void OnlyTheClientsOwnObjectGoesByTheMotionsAskedOfIt()
        {
            const uint Ready = (uint)MotionCommand.Ready;
            const uint WalkForward = (uint)MotionCommand.WalkForward;
            const uint RunForward = (uint)MotionCommand.RunForward;
            const uint TurnRight = (uint)MotionCommand.TurnRight;

            var player = PlaceOne(90.0f);
            var other = PlaceOne(96.0f);

            // an object the server knows nothing of
            var prop = rig.Place(102.0f);

            world.PlayerObject = player;

            // Another player's character runs, as its player made it. Here it goes by the motions the server gives.
            Assert.IsTrue(other.AcceptMovement(1, 0, autonomous: true));

            other.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState { ForwardCommand = RunForward }, 0, false);

            Assert.AreEqual(RunForward, other.InqInterpretedMotionState().ForwardCommand);

            // and keeps to them when its motions are applied again, as they are when it lands
            other.GetMotionInterp().ApplyCurrentMovement(true, true);

            Assert.AreEqual(RunForward, other.InqInterpretedMotionState().ForwardCommand);

            other.GetMotionInterp().ReportExhaustion();

            Assert.AreEqual(RunForward, other.InqInterpretedMotionState().ForwardCommand);

            foreach (var own in new[] { player, prop })
            {
                Assert.AreEqual(WeenieError.None, own.DoMotion(WalkForward, new MovementParameters()));

                // the server stops the object: that is what it does, while the server's word is the last
                Assert.IsTrue(own.AcceptMovement(1, 0, autonomous: false));

                own.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState(), 0, false);
                own.GetMotionInterp().ApplyCurrentMovement(true, true);

                Assert.AreEqual(Ready, own.InqInterpretedMotionState().ForwardCommand);

                // a motion is asked of it again: it goes by all that was asked of it
                Assert.AreEqual(WeenieError.None, own.DoMotion(TurnRight, new MovementParameters()));

                own.GetMotionInterp().ApplyCurrentMovement(true, true);

                Assert.AreEqual(WalkForward, own.InqInterpretedMotionState().ForwardCommand);

                own.InqInterpretedMotionState().ForwardCommand = Ready;
                own.GetMotionInterp().ReportExhaustion();

                Assert.AreEqual(WalkForward, own.InqInterpretedMotionState().ForwardCommand);
            }
        }

        [TestMethod]
        public void ThePlayerDoesNotRepeatWhatItDidItself()
        {
            const uint Wave = (uint)MotionCommand.Wave;

            var player = PlaceOne(90.0f);
            var other = PlaceOne(96.0f);

            world.PlayerObject = player;

            // the server's word on an object lists what the object did of late: another's object does all of it
            Assert.IsTrue(other.AcceptMovement(1, 0, autonomous: true));

            other.ApplyInterpretedMovement(NonCombat, Waving(1, autonomous: true), 0, false);

            Assert.AreEqual(1, other.InqInterpretedMotionState().Actions.Count);

            // the player's object has done its own already
            Assert.IsTrue(player.AcceptMovement(1, 0, autonomous: false));

            player.ApplyInterpretedMovement(NonCombat, Waving(1, autonomous: true), 0, false);

            Assert.AreEqual(0, player.InqInterpretedMotionState().Actions.Count);

            // and does what the server made it do
            Assert.IsTrue(player.AcceptMovement(2, 0, autonomous: false));

            player.ApplyInterpretedMovement(NonCombat, Waving(1, autonomous: false), 0, false);

            Assert.AreEqual(1, player.InqInterpretedMotionState().Actions.Count);

            InterpretedMotionState Waving(int stamp, bool autonomous)
            {
                var state = new InterpretedMotionState();

                state.AddAction(Wave, 1.0f, stamp, autonomous);

                return state;
            }
        }

        [TestMethod]
        public void AnObjectInNoCellIsPutWhereTheServerHasIt()
        {
            var obj = PlaceOne(96.0f);
            var goal = Ahead(obj, 5.0f);

            obj.LeaveWorld();

            Assert.IsNull(obj.CurCell);

            // the same count of teleports, and in the air: it is put there all the same
            Assert.IsTrue(obj.MoveOrTeleport(goal, 0, contact: false));
            Assert.IsNotNull(obj.CurCell);
            Assert.IsLessThan(0.5f, obj.Position.Distance(goal));
        }

        [TestMethod]
        public void ATeleportEndsWhatTheObjectWasDoing()
        {
            var obj = PlaceOne(96.0f);
            var other = PlaceOne(100.0f);

            obj.ApplyMoveToPosition(NonCombat, Ahead(obj, 20.0f), new MovementParameters(), 1.0f);
            obj.StickToObject(other.Id);

            Assert.IsTrue(obj.IsMovingTo());
            Assert.IsTrue(obj.IsSticky);

            Assert.IsTrue(obj.MoveOrTeleport(Ahead(obj, 40.0f), 1, contact: true));

            Assert.IsFalse(obj.IsMovingTo(), "it still goes where it went before the teleport");
            Assert.IsFalse(obj.IsSticky, "it still stays at the other object");
        }

        [TestMethod]
        public void AnObjectWhoseGoalTeleportsNeitherGoesToItNorStaysAtIt()
        {
            var obj = PlaceOne(96.0f);
            var other = PlaceOne(100.0f);

            obj.ApplyMoveToObject(NonCombat, other.Id, other.Position, new MovementParameters(), 1.0f);
            obj.StickToObject(other.Id);

            Assert.IsTrue(obj.IsMovingTo());
            Assert.IsTrue(obj.IsSticky);

            // one telling for both: the move ends first and forgets the goal, and the hold must still hear whose word it was
            Assert.IsTrue(other.MoveOrTeleport(Ahead(other, 40.0f), 1, contact: true));

            Assert.IsFalse(obj.IsMovingTo(), "it still goes to the object that teleported");
            Assert.IsFalse(obj.IsSticky, "it still stays at the object that teleported");
        }

        [TestMethod]
        public void AnObjectStaysAtTheCarrierOfWhatItIsToldToStayAt()
        {
            var obj = PlaceOne(96.0f);
            var other = PlaceOne(100.0f);
            var carried = rig.Carried(other);

            obj.StickToObject(carried.Id);

            Assert.IsTrue(obj.IsSticky);
            Assert.AreEqual(other.Id, obj.PositionManager.StickyManager.TargetId);
        }

        [TestMethod]
        public void AnObjectFarFromThePlayerStopsWalkingToWhereItWas()
        {
            var player = PlaceOne(140.0f);
            var obj = PlaceOne(150.0f);

            world.PlayerObject = player;

            Step(obj, 0.05);

            Assert.IsTrue(obj.MoveOrTeleport(Ahead(obj, 3.0f), 0, contact: true));
            Assert.IsTrue(obj.IsInterpolating());

            // the player goes far away
            var away = player.Position;

            away.Frame.Origin.X = 30.0f;
            away.Frame.Origin.Z = world.GetLandblock(away.Cell | 0xFFFF).GetZ(away.Frame.Origin) + 0.05f;
            away.Cell = LandDefs.GetOutdoorCell(away.Cell | 0xFFFF, away.Frame.Origin);

            Assert.AreEqual(SetPositionError.OK, player.SetPositionSimple(away, true));

            Step(obj, 0.05);

            Assert.IsGreaterThan(96.0f, obj.PlayerDistance);

            var next = Ahead(obj, 2.0f);

            Assert.IsTrue(obj.MoveOrTeleport(next, 0, contact: true));
            Assert.IsFalse(obj.IsInterpolating(), "it is still walked to where the server had it before");
            Assert.IsLessThan(0.3f, obj.Position.Distance(next));
        }

        [TestMethod]
        public void AnObjectAtRestTakesTheServersHeadingAndOneThatGoesSomewhereKeepsItsOwn()
        {
            var player = PlaceOne(90.0f);
            var obj = PlaceOne(96.0f);

            world.PlayerObject = player;

            Step(obj, 0.05);

            var turned = obj.Position;

            turned.Frame.SetHeading(180.0f);

            Assert.IsTrue(obj.MoveOrTeleport(turned, 0, contact: true));
            Assert.AreEqual(180.0f, obj.GetHeading(), 0.01f);

            // on its way somewhere the heading is the object's own business
            obj.ApplyMoveToPosition(NonCombat, Ahead(obj, 6.0f), new MovementParameters(), 1.0f);

            Assert.IsTrue(obj.IsMovingTo());

            var heading = obj.GetHeading();

            turned = obj.Position;
            turned.Frame.SetHeading(270.0f);

            Assert.IsTrue(obj.MoveOrTeleport(turned, 0, contact: true));
            Assert.AreEqual(heading, obj.GetHeading(), 0.01f);
        }

        [TestMethod]
        public void HidingAnObjectHidesWhatItCarries()
        {
            var obj = PlaceOne(96.0f);
            var carried = rig.Carried(obj);

            var state = obj.State;
            var carriedState = carried.State;

            Assert.AreEqual((PhysicsState)0, carriedState & PhysicsState.NoDraw);

            obj.SetHidden(true, false);

            Assert.AreEqual((state | PhysicsState.Hidden | PhysicsState.IgnoreCollisions) & ~PhysicsState.ReportCollisions, obj.State);
            Assert.AreEqual(carriedState | PhysicsState.NoDraw, carried.State);

            obj.SetHidden(false, false);

            Assert.AreEqual(state, obj.State);
            Assert.AreEqual(carriedState, carried.State);

            Assert.IsTrue(obj.SetNoDraw(true, false));
            Assert.AreEqual(state | PhysicsState.NoDraw, obj.State);

            Assert.IsTrue(obj.SetNoDraw(false, false));
            Assert.AreEqual(state, obj.State);
        }

        [TestMethod]
        public void AnObjectWithoutACellLeavesWhatItCarriesAlone()
        {
            var obj = PlaceOne(96.0f);
            var carried = rig.Carried(obj);

            carried.RemoveShadowsFromCells();

            Assert.AreEqual(0, carried.ShadowObjects.Count);

            var cellId = obj.Position.Cell;

            // No path of the library leaves an object without a cell id while what it carries has one, so it is set by hand.
            obj.Position.Cell = 0;
            obj.RecalcCrossCells();
            obj.Position.Cell = cellId;

            Assert.AreEqual(0, carried.ShadowObjects.Count, "the carried object was put into cells again");

            obj.RecalcCrossCells();

            Assert.AreNotEqual(0, carried.ShadowObjects.Count, "the carried object was not put into cells with the one that carries it");
        }

        [TestMethod]
        public void TheServersWordOnAMovementCarriesItsDetails()
        {
            var obj = PlaceOne(96.0f, East);
            var other = PlaceOne(100.0f);

            // the object it stays at, and the long jump it gathers power for
            obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState(), other.Id, standingLongJump: true);

            Assert.IsTrue(obj.IsSticky);
            Assert.AreEqual(other.Id, obj.GetStickyObject());
            Assert.IsTrue(obj.GetMotionInterp().StandingLongJump);

            // the next word ends both
            obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState(), 0, standingLongJump: false);

            Assert.IsFalse(obj.IsSticky, "the server's next word left the object at the other");
            Assert.IsFalse(obj.GetMotionInterp().StandingLongJump);

            // a move carries the run rate
            obj.ApplyMoveToPosition(NonCombat, Ahead(obj, 6.0f), new MovementParameters(), 1.5f);

            Assert.AreEqual(1.5f, obj.GetMotionInterp().MyRunRate);
            Assert.IsTrue(obj.IsMovingTo());

            // and the next word ends the move
            obj.ApplyInterpretedMovement(NonCombat, new InterpretedMotionState(), 0, standingLongJump: false);

            Assert.IsFalse(obj.IsMovingTo(), "the server's next word did not end the move");

            obj.ApplyMoveToObject(NonCombat, other.Id, other.Position, new MovementParameters(), 1.25f);

            Assert.AreEqual(1.25f, obj.GetMotionInterp().MyRunRate);

            // the stance comes with every word
            obj.ApplyTurnToHeading(HandCombat, new MovementParameters { DesiredHeading = 10.0f });

            Assert.AreEqual(HandCombat, obj.InqInterpretedMotionState().CurrentStyle);
        }

        [TestMethod]
        public void AnObjectGoesToTheOtherAndNotToWhereTheServerLastHadIt()
        {
            var obj = PlaceOne(96.0f);
            var other = PlaceOne(102.0f);

            // the server's place for the other is old: it lies the other way
            obj.ApplyMoveToObject(NonCombat, other.Id, Ahead(obj, -20.0f), new MovementParameters(), 1.0f);

            SimulateAll(12.0);

            Assert.IsFalse(obj.IsMovingTo(), "the move did not end");
            Assert.IsLessThan(2.0f, obj.Position.Distance(other.Position));
        }

        [TestMethod]
        public void AnObjectTurnsToAnotherAsTheServerSays()
        {
            var obj = PlaceOne(96.0f);
            var other = PlaceOne(102.0f);

            // the other is to the east: the heading that comes with the word is for a client that does not know the other
            obj.ApplyTurnToObject(NonCombat, other.Id, 250.0f, new MovementParameters());

            SimulateAll(6.0);

            Assert.IsFalse(obj.IsMovingTo(), "the turn did not end");
            Assert.AreEqual(East, obj.Position.Heading(other.Position), 1.0f);
            Assert.AreEqual(East, obj.GetHeading(), 1.0f);
        }

        [TestMethod]
        public void AnObjectToldToMoveIsActiveFromThenOn()
        {
            var obj = PlaceOne(96.0f);

            // no creature: a creature is made active by the velocity that it is given when its motions begin
            var second = rig.Place(110.0f);
            var third = PlaceOne(84.0f);

            // as objects that have not moved yet
            obj.MovementManager = null;
            second.MovementManager = null;
            third.MovementManager = null;

            obj.TransientState &= ~TransientStateFlags.Active;
            second.TransientState &= ~TransientStateFlags.Active;

            obj.TurnToHeading(new MovementParameters { DesiredHeading = 90.0f });

            Assert.IsTrue(obj.IsActive(), "an object that was told to turn rests");

            second.GetMotionInterp();

            Assert.IsTrue(second.IsActive(), "an object that was asked for its motions rests");

            // an object that is active keeps the time of its last update: the time since then is not lost
            Assert.IsTrue(third.IsActive());

            third.UpdateTime = now - 0.02;

            var updated = third.UpdateTime;

            third.TurnToHeading(new MovementParameters { DesiredHeading = 90.0f });

            Assert.AreEqual(updated, third.UpdateTime);
        }

        [TestMethod]
        public void TheServersNextWordEndsAMoveThatIsUnderWay()
        {
            var obj = PlaceOne(96.0f, East);
            var goal = Ahead(obj, 30.0f);

            obj.ApplyMoveToPosition(NonCombat, goal, new MovementParameters(), 1.0f);

            SimulateAll(1.5);

            Assert.IsTrue(obj.IsMovingTo());

            var left = obj.Position.Distance(goal);

            Assert.IsGreaterThan(15.0f, left);

            // a turn that does not ask for a stop first
            obj.ApplyTurnToHeading(NonCombat, new MovementParameters { DesiredHeading = 180.0f, StopCompletely = false });

            SimulateAll(6.0);

            Assert.IsFalse(obj.IsMovingTo(), "the turn did not end");
            Assert.AreEqual(180.0f, obj.GetHeading(), 1.0f);
            Assert.AreEqual(left, obj.Position.Distance(goal), 1.0f, "the object went on to where it was going");
        }

        [TestMethod]
        public void AnObjectThatPassesItsGoalIsNotThereYet()
        {
            var obj = PlaceOne(96.0f, East);
            var goal = Ahead(obj, 3.0f);

            // nearer than a step is long: the object steps past the goal
            obj.ApplyMoveToPosition(NonCombat, goal, new MovementParameters { DistanceToObject = 0.001f, UseSpheres = false }, 1.0f);

            var last = obj.Position.Distance(goal);
            var passed = false;

            for (var i = 0; i < 600 && obj.IsMovingTo(); i++)
            {
                Simulate(obj, ClientRig.Tick);

                var distance = obj.Position.Distance(goal);

                if (distance > last && last < 1.0f)
                {
                    passed = true;
                    break;
                }

                last = distance;
            }

            Assert.IsTrue(passed, "the object did not step past its goal");

            // a server takes a monster that near for arrived; the retail client does not
            Assert.IsTrue(obj.IsMovingTo(), "the move ended beside its goal");
        }

        [TestMethod]
        public void AnObjectThatTurnsOnItsWayIsNotSetOnItsHeading()
        {
            var obj = PlaceOne(96.0f, East);
            var goal = Ahead(obj, 30.0f);

            obj.ApplyMoveToPosition(NonCombat, goal, new MovementParameters(), 1.0f);

            Simulate(obj, 1.5);

            Assert.IsTrue(obj.IsMovingTo());

            var moveTo = obj.MovementManager.MoveToManager;

            Assert.AreEqual(0u, moveTo.AuxCommand);

            // pushed off its heading, it turns while it walks
            obj.SetHeading(obj.GetHeading() + 60.0f, true);

            var turned = false;

            for (var i = 0; i < 600 && obj.IsMovingTo(); i++)
            {
                Simulate(obj, ClientRig.Tick);

                if (moveTo.AuxCommand != 0)
                    turned = true;
                else if (turned)
                    break;
            }

            Assert.IsTrue(turned, "the object did not turn on its way");
            Assert.AreEqual(0u, moveTo.AuxCommand);

            // The turn ends within twenty degrees of the goal. A server then sets a monster on the heading; the retail client does not.
            var off = Math.Abs(obj.Position.Heading(goal) - obj.GetHeading());

            Assert.IsGreaterThan(1.0f, off, "the object was set on the heading to its goal");
            Assert.IsLessThan(21.0f, off);
        }

        [TestMethod]
        public void AJumpWaitsForAMotionThatForbidsIt()
        {
            var obj = PlaceOne(96.0f);
            var interp = obj.GetMotionInterp();

            Assert.AreEqual(WeenieError.None, obj.DoMotion((uint)MotionCommand.Crouch, new MovementParameters()));

            for (var i = 0; i < 300 && interp.PendingMotions.Count > 0; i++)
                Simulate(obj, ClientRig.Tick);

            Assert.AreEqual(0, interp.PendingMotions.Count, "the object did not get down");

            // It gets up again. It is standing as far as its state goes, but the one motion that is under way began from a crouch.
            Assert.AreEqual(WeenieError.None, obj.DoMotion((uint)MotionCommand.Ready, new MovementParameters()));
            Assert.AreEqual(1, interp.PendingMotions.Count);
            Assert.AreEqual((uint)MotionCommand.Ready, obj.InqInterpretedMotionState().ForwardCommand);

            Assert.AreEqual(WeenieError.YouCantJumpFromThisPosition, interp.JumpIsAllowed(0.5f, 0));
        }

        /// <summary>
        /// A player that moves passes through every missile, as in retail (OBJECTINFO::missile_ignore).
        /// Only a server stops it at a missile that is aimed at it or at nothing.
        /// </summary>
        [TestMethod]
        public void APlayerPassesThroughEveryMissile()
        {
            foreach (var (world, passes) in new[] { (rig.World, true), (Worlds.Require(), false) })
            {
                var player = new PhysicsObj(world);

                player.MakeAnimObject(ClientRig.Human, true);
                player.SetObjectId(0x50000123);

                var other = new PhysicsObj(world);

                other.MakeAnimObject(ClientRig.Human, true);
                other.SetObjectId(0x50000124);

                var missile = new PhysicsObj(world);

                missile.MakeAnimObject(ClientRig.Human, true);
                missile.SetObjectId(0x80030190);
                missile.State |= PhysicsState.Missile;

                var info = new global::ACE.Physics.Common.ObjectInfo();

                info.Init(player, global::ACE.Physics.Common.ObjectInfoState.Default);

                Assert.AreEqual(passes, info.MissileIgnore(missile), $"{world.Role}: a missile aimed at nothing");

                missile.ProjectileTarget = player;

                Assert.AreEqual(passes, info.MissileIgnore(missile), $"{world.Role}: a missile aimed at the player");

                missile.ProjectileTarget = other;

                Assert.IsTrue(info.MissileIgnore(missile), $"{world.Role}: a missile aimed at another");

                missile.DestroyObject();
                other.DestroyObject();
                player.DestroyObject();
            }
        }

        /// <summary>
        /// A place on the west edge of a landblock is found in a cell of the landblock next to it. A client's object enters there,
        /// as in retail. A server's is refused: its host keeps it by the landblock that was asked for.
        /// </summary>
        [TestMethod]
        public void AnObjectEntersTheWorldOnTheEdgeOfALandblock()
        {
            // open land on both sides of its west edge
            const uint landblockId = 0x0D4AFFFF;

            Assert.IsFalse(EntersOnTheWestEdge(Worlds.Require(), landblockId, out _), "a server's object changed its landblock on the way in");

            Assert.IsTrue(EntersOnTheWestEdge(rig.World, landblockId, out var position), "a client's object was refused on the edge of a landblock");

            Assert.AreEqual(0x0C4Au, position.Cell >> 16, "the place was not found in the landblock to the west");
            Assert.AreEqual(192.0f, position.Frame.Origin.X, 0.01f);
        }

        private static bool EntersOnTheWestEdge(PhysicsWorld world, uint landblockId, out WorldPosition position)
        {
            var point = new Vector3(0, 108.0f, 0);

            point.Z = world.GetLandblock(landblockId).GetZ(point) + 0.05f;

            var obj = new PhysicsObj(world);

            obj.MakeAnimObject(ClientRig.Human, true);
            obj.SetObjectId(0x80030191);
            obj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;

            var cellId = LandDefs.GetOutdoorCell(landblockId, point);

            obj.Position.Cell = cellId;

            var entered = obj.EnterWorld(new WorldPosition(cellId, new WorldFrame(point, Quaternion.Identity))) && obj.CurCell != null;

            position = obj.Position;

            obj.DestroyObject();

            return entered;
        }

        /// <summary>
        /// An object that runs at an edge it does not go over slides along it, at what its speed comes to that way.
        /// Here the edge is where level ground ends: the object has a walkable polygon under it and none ahead.<para />
        /// retail: CTransition::edge_slide, SPHEREPATH::precipice_slide
        /// </summary>
        [TestMethod]
        public void AnObjectThatRunsAtAPrecipiceSlidesAlongItAtItsSpeedThatWay()
        {
            // Level ground in landblock 0xA21E that ends to the south, along a line from west to east.
            // The object looks 30 degrees west of south, so half of its 4 m a second is westwards.
            var start = new WorldFrame(new Vector3(128.5f, 118.6f, 576.005f), Quaternion.Identity);

            start.SetHeading(210.0f);

            var (from, to) = RunAtAnEdge(0xA21E002D, start, 2.0);

            Assert.AreEqual(from.Y, to.Y, 0.01f, "the object left the edge");
            Assert.AreEqual(from.Z, to.Z, 0.01f, "the object went over the edge");
            Assert.AreEqual(-4.0f, to.X - from.X, 0.1f, "the object went along the edge at another speed than it runs that way");
        }

        /// <summary>
        /// The same at an edge where the ground ahead is too steep to walk.<para />
        /// The place is in landblock 0x0907: ground to the south, a drop to the north, and the edge between them runs east along y = 48.
        /// A retail client's character ran at it facing east-north-east and went east at its speed in that direction
        /// (the capture replay of Mag-ACClient, its ACE-ISSUES.md).<para />
        /// retail: CTransition::edge_slide, CTransition::cliff_slide
        /// </summary>
        [TestMethod]
        public void AnObjectThatRunsAtGroundTooSteepToWalkSlidesAlongItAtItsSpeedThatWay()
        {
            // it looks 61 degrees east of north
            var start = new WorldFrame(new Vector3(150.36f, 47.5f, 69.65f), new Quaternion(0, 0, 0.506f, -0.863f));

            var (from, to) = RunAtAnEdge(0x09070032, start, 3.0);

            Assert.IsLessThan(48.1f, to.Y, "the object went over the edge");

            // 4 m a second, and 0.87 of it eastwards: 10.4 m on the level. The edge rises here.
            Assert.IsGreaterThan(9.0f, to.X - from.X, "the object went along the edge slower than it runs that way");
        }

        /// <summary>
        /// Puts a human that slides at edges into the world, has it run for a second, and gives where it is then and after the seconds asked for.
        /// </summary>
        private (Vector3 From, Vector3 To) RunAtAnEdge(uint cellId, WorldFrame start, double seconds)
        {
            var obj = new PhysicsObj(world);

            obj.MakeAnimObject(ClientRig.Human, true);
            obj.SetObjectId(0x80030192);
            obj.SetMotionTableId(ClientRig.HumanMotionTable);
            obj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide;
            obj.Position.Cell = cellId;

            try
            {
                Assert.IsTrue(obj.EnterWorld(new WorldPosition(cellId, start)), "the object found no place to stand");

                world.PlayerObject = obj;

                SimulateAll(1.0);

                Assert.AreEqual(WeenieError.None, obj.DoMotion((uint)MotionCommand.RunForward, new MovementParameters()));

                SimulateAll(1.0);

                var from = obj.Position.Frame.Origin;

                SimulateAll(seconds);

                return (from, obj.Position.Frame.Origin);
            }
            finally
            {
                world.PlayerObject = null;
                obj.DestroyObject();
            }
        }

        /// <summary>
        /// retail: CMotionInterp::DoMotion and StopMotion carry a motion out with all the parameters they were given.
        /// A server's world hands on some of them: not the context, and not that no jump may begin.
        /// </summary>
        [TestMethod]
        public void AMotionIsCarriedOutWithAllOfItsParameters()
        {
            var obj = PlaceOne(96.0f);
            var interp = obj.GetMotionInterp();

            var asked = new MovementParameters { ContextId = 7, DisableJumpDuringLink = true };

            Assert.AreEqual(WeenieError.None, obj.DoMotion((uint)MotionCommand.WalkForward, asked));

            var begun = interp.PendingMotions.Last();

            Assert.AreEqual((uint)MotionCommand.WalkForward, begun.Motion);
            Assert.AreEqual(7, begun.ContextId);
            Assert.AreEqual(WeenieError.YouCantJumpFromThisPosition, begun.JumpErrorCode);

            asked.ContextId = 8;

            Assert.AreEqual(WeenieError.None, obj.StopMotion((uint)MotionCommand.WalkForward, asked, false));
            Assert.AreEqual(8, interp.PendingMotions.Last().ContextId);
        }

        /// <summary>
        /// retail: CMotionInterp::ReportExhaustion begins the object's motions again and leaves a jump allowed.
        /// A server's world forbids a jump until those motions are over.
        /// </summary>
        [TestMethod]
        public void AnObjectOutOfBreathCanStillJump()
        {
            var obj = PlaceOne(96.0f);
            var interp = obj.GetMotionInterp();

            Assert.AreEqual(WeenieError.None, obj.DoMotion((uint)MotionCommand.RunForward, new MovementParameters()));

            for (var i = 0; i < 300 && interp.PendingMotions.Count > 0; i++)
                Simulate(obj, ClientRig.Tick);

            Assert.AreEqual(0, interp.PendingMotions.Count, "the run did not begin");

            interp.ReportExhaustion();

            Assert.AreNotEqual(0, interp.PendingMotions.Count, "nothing began again");

            foreach (var pending in interp.PendingMotions)
                Assert.AreEqual(WeenieError.None, pending.JumpErrorCode, $"motion {pending.Motion:X8}");
        }

        /// <summary>
        /// retail: CMotionInterp::SetHoldKey holds the run key as well as letting go of it, and works the object's motions out again.
        /// A server's world only lets go of it.
        /// </summary>
        [TestMethod]
        public void TheRunKeyTurnsThePlayersWalkIntoARun()
        {
            const uint WalkForward = (uint)MotionCommand.WalkForward;
            const uint RunForward = (uint)MotionCommand.RunForward;

            var player = PlaceOne(96.0f);
            var interp = player.GetMotionInterp();

            world.PlayerObject = player;

            Assert.AreEqual(WeenieError.None, player.DoMotion(WalkForward, new MovementParameters()));
            Assert.AreEqual(WalkForward, player.InqInterpretedMotionState().ForwardCommand);

            interp.SetHoldKey(HoldKey.Run, false);

            Assert.AreEqual(HoldKey.Run, interp.RawState.CurrentHoldKey);
            Assert.AreEqual(RunForward, player.InqInterpretedMotionState().ForwardCommand);

            interp.SetHoldKey(HoldKey.None, false);

            Assert.AreEqual(HoldKey.None, interp.RawState.CurrentHoldKey);
            Assert.AreEqual(WalkForward, player.InqInterpretedMotionState().ForwardCommand);
        }

        /// <summary>
        /// retail: CMotionInterp::motion_allows_jump and jump_charge_is_allowed of the last client (11.6096).<para />
        /// A server's world keeps today's server's rule, which MovementTests compare: Falling for Fallen, and the purple power-ups three
        /// numbers off, which are the client of 2013's numbers in the last client's enum.
        /// </summary>
        [TestMethod]
        public void AJumpBeginsFromTheMotionsTheLastRetailClientAllows()
        {
            var obj = PlaceOne(96.0f);
            var interp = obj.GetMotionInterp();

            var refused = new[]
            {
                MotionCommand.Fallen, MotionCommand.Sanctuary, MotionCommand.WoahDuplicate2,
                MotionCommand.Reload, MotionCommand.Pickup, MotionCommand.AimLevel, MotionCommand.MagicPray,
                MotionCommand.Crouch, MotionCommand.Sleeping, MotionCommand.MagicPowerUp01, MotionCommand.MagicPowerUp10,
                MotionCommand.MagicPowerUp01Purple, MotionCommand.MagicPowerUp08Purple, MotionCommand.MagicPowerUp10Purple,
            };

            var allowed = new[]
            {
                MotionCommand.Ready, MotionCommand.RunForward, MotionCommand.Falling,
                MotionCommand.TripleThrustLow, MotionCommand.TripleThrustHigh, MotionCommand.Helper,
            };

            foreach (var motion in refused)
                Assert.AreEqual(WeenieError.YouCantJumpFromThisPosition, interp.MotionAllowsJump((uint)motion), motion.ToString());

            foreach (var motion in allowed)
                Assert.AreEqual(WeenieError.None, interp.MotionAllowsJump((uint)motion), motion.ToString());

            // a jump is not charged from Sanctuary either
            Assert.AreEqual(WeenieError.None, interp.JumpChargeIsAllowed());

            obj.InqInterpretedMotionState().ForwardCommand = (uint)MotionCommand.Sanctuary;

            Assert.AreEqual(WeenieError.YouCantJumpFromThisPosition, interp.JumpChargeIsAllowed());
            Assert.AreEqual(WeenieError.YouCantJumpFromThisPosition, interp.ChargeJump());
        }

        /// <summary>
        /// retail: MoveToManager::MoveToPosition turns the object at the end when this move asks for it.
        /// A server's world goes by what the move before this one asked for.
        /// </summary>
        [TestMethod]
        public void AnObjectTurnsAtTheEndOfAMoveThatAsksForIt()
        {
            var obj = PlaceOne(96.0f);
            var goal = Ahead(obj, 6.0f);

            obj.ApplyMoveToPosition(NonCombat, goal, new MovementParameters { UseFinalHeading = true, DesiredHeading = 200.0f }, 1.0f);

            Simulate(obj, 15.0);

            Assert.IsFalse(obj.IsMovingTo(), "the move did not end");
            Assert.IsLessThan(1.0f, obj.Position.Distance(goal));
            Assert.AreEqual(200.0f, obj.GetHeading(), 0.5f);

            // the next move does not ask for it: the object stays as it walked, to the east
            obj.ApplyMoveToPosition(NonCombat, Ahead(obj, 6.0f), new MovementParameters { DesiredHeading = 300.0f }, 1.0f);

            Simulate(obj, 15.0);

            Assert.IsFalse(obj.IsMovingTo(), "the second move did not end");
            Assert.AreEqual(East, obj.GetHeading(), 25.0f);
        }

        /// <summary>
        /// retail: MoveToManager::InitializeLocalVariables clears the flags of a move that ends, and sets the two distances
        /// that its progress is measured by to the largest number. A server's world leaves all three.
        /// </summary>
        [TestMethod]
        public void AMoveThatEndsLeavesNoneOfItsFlags()
        {
            var obj = PlaceOne(96.0f);

            obj.ApplyMoveToPosition(NonCombat, Ahead(obj, 6.0f), new MovementParameters(), 1.0f);

            var moveTo = obj.MovementManager.MoveToManager;

            Assert.AreNotEqual((MovementParams)0, moveTo.MovementParams.Flags);

            Simulate(obj, 12.0);

            Assert.IsFalse(obj.IsMovingTo(), "the move did not end");

            Assert.AreEqual((MovementParams)0, moveTo.MovementParams.Flags);
            Assert.AreEqual(float.MaxValue, moveTo.PreviousDistance);
            Assert.AreEqual(float.MaxValue, moveTo.OriginalDistance);
        }

        /// <summary>
        /// retail: MoveToManager::TurnToHeading begins the turn in the call.
        /// A server's world begins it at the object's next update on the ground.
        /// </summary>
        [TestMethod]
        public void ATurnBeginsWhenTheServerAsksForIt()
        {
            var obj = PlaceOne(96.0f);

            obj.ApplyTurnToHeading(NonCombat, new MovementParameters { DesiredHeading = 120.0f });

            Assert.AreEqual((uint)MotionCommand.TurnRight, obj.MovementManager.MoveToManager.CurrentCommand);
            Assert.AreEqual((uint)MotionCommand.TurnRight, obj.InqInterpretedMotionState().TurnCommand);
        }

        private double now => rig.Now;

        private bool Step(PhysicsObj obj, double seconds)
        {
            return rig.Step(obj, seconds);
        }

        private void Simulate(PhysicsObj obj, double seconds)
        {
            rig.Simulate(seconds);
        }

        private void SimulateAll(double seconds)
        {
            rig.Simulate(seconds);
        }

        private PhysicsObj PlaceOne(float x, float heading = 0.0f)
        {
            return rig.Place(x, new Creature(), heading);
        }

        private PhysicsObj PlaceOne(float x, out Creature weenie)
        {
            weenie = new Creature();

            return rig.Place(x, weenie);
        }

        private WorldPosition Ahead(PhysicsObj obj, float distance)
        {
            return rig.Ahead(obj, distance);
        }
    }
}
