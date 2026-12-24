using System;
using System.Collections.Generic;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Client;
using ACE.Physics.Common;

using MovementParameters = global::ACE.Physics.Common.MovementParameters;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using RawMotionState = global::ACE.Physics.Common.RawMotionState;
using TransientStateFlags = global::ACE.Physics.Common.TransientStateFlags;
using WeenieObject = global::ACE.Physics.Common.WeenieObject;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library's command interpreter: keys, the mouse, auto run and a jump move the player of a client's world, and the server is told.
    /// <para />
    /// There is nothing to compare with. The code is written from the retail client, and these tests show that it does what that code
    /// is read to do.
    /// </summary>
    [TestClass]
    public class CommandInterpreterTests
    {
        private const uint Ready = (uint)MotionCommand.Ready;
        private const uint WalkForward = (uint)MotionCommand.WalkForward;
        private const uint WalkBackwards = (uint)MotionCommand.WalkBackwards;
        private const uint RunForward = (uint)MotionCommand.RunForward;
        private const uint TurnRight = (uint)MotionCommand.TurnRight;
        private const uint TurnLeft = (uint)MotionCommand.TurnLeft;
        private const uint SideStepRight = (uint)MotionCommand.SideStepRight;
        private const uint SideStepLeft = (uint)MotionCommand.SideStepLeft;
        private const uint Jump = (uint)MotionCommand.Jump;
        private const uint Crouch = (uint)MotionCommand.Crouch;
        private const uint Sitting = (uint)MotionCommand.Sitting;
        private const uint MouseLook = (uint)MotionCommand.MouseLook;
        private const uint NonCombat = (uint)MotionCommand.NonCombat;
        private const uint HandCombat = (uint)MotionCommand.HandCombat;
        private const uint DualWieldCombat = (uint)MotionCommand.DualWieldCombat;
        private const uint HoldRun = (uint)MotionCommand.HoldRun;
        private const uint HoldSidestep = (uint)MotionCommand.HoldSidestep;
        private const uint AutoRun = (uint)MotionCommand.AutoRun;
        private const uint Wave = (uint)MotionCommand.Wave;
        private const float East = 90.0f;

        private ClientRig rig;
        private Recorder interp;
        private PhysicsObj player;

        private sealed class Human : WeenieObject
        {
            public bool CanPayForAJump = true;
            public float RunRate = 1.0f;

            public override bool IsCreature => true;

            public override bool InqRunRate(ref float rate)
            {
                rate = RunRate;
                return true;
            }

            public override bool InqJumpVelocity(float extent, out float velocityZ)
            {
                velocityZ = 3.0f + 6.0f * extent;
                return true;
            }

            public override float JumpStaminaCost(float extent, int staminaCost)
            {
                return CanPayForAJump ? 1 : 0;
            }
        }

        // an interpreter that keeps what it would send
        private sealed class Recorder : CommandInterpreter
        {
            public int MoveToStates;
            public int Positions;
            public int Jumps;
            public uint Forward;
            public float ForwardSpeed;
            public uint Turn;
            public uint SideStep;
            public HoldKey HoldKey;
            public bool Contact;
            public bool LongJump;
            public float JumpExtent;
            public Vector3 JumpVelocity;
            public WorldPosition Position;
            public bool TogglesRun;
            public readonly List<int> ActionStamps = new List<int>();
            public readonly List<bool> ActionsByThePlayer = new List<bool>();
            public readonly List<uint> AutonomyLevels = new List<uint>();

            // what the server is asked for at autonomy level 0
            public readonly List<string> Asked = new List<string>();
            public readonly List<WeenieError> Refused = new List<WeenieError>();
            public readonly List<bool> AutoRunSaid = new List<bool>();

            public Recorder(PhysicsWorld world) : base(world)
            {
            }

            protected override void SendMoveToState(RawMotionState rawState, in WorldPosition position, bool contact, bool standingLongJump, in MovementStamps stamps)
            {
                MoveToStates++;
                Forward = rawState.ForwardCommand;
                ForwardSpeed = rawState.ForwardSpeed;
                Turn = rawState.TurnCommand;
                SideStep = rawState.SideStepCommand;
                HoldKey = rawState.CurrentHoldKey;
                Contact = contact;
                LongJump = standingLongJump;
                Position = position;

                ActionStamps.Clear();
                ActionsByThePlayer.Clear();

                foreach (var action in rawState.Actions)
                {
                    ActionStamps.Add(action.Stamp);
                    ActionsByThePlayer.Add(action.Autonomous);
                }
            }

            protected override void SendAutonomyLevel(uint level)
            {
                AutonomyLevels.Add(level);
            }

            protected override void SendDoMovement(uint motion, float speed, HoldKey holdKey)
            {
                Asked.Add(FormattableString.Invariant($"do {motion:X8} {speed} {holdKey}"));
            }

            protected override void SendStopMovement(uint motion, HoldKey holdKey)
            {
                Asked.Add(FormattableString.Invariant($"stop {motion:X8} {holdKey}"));
            }

            protected override void SendJumpNonAutonomous(float extent)
            {
                Asked.Add(FormattableString.Invariant($"jump {extent}"));
            }

            protected override void SendAutonomousPosition(in WorldPosition position, bool contact, in MovementStamps stamps)
            {
                Positions++;
                Position = position;
                Contact = contact;
            }

            protected override void SendJump(float extent, Vector3 velocity, in WorldPosition position, in MovementStamps stamps)
            {
                Jumps++;
                JumpExtent = extent;
                JumpVelocity = velocity;
            }

            protected override bool UITogglesRun()
            {
                return TogglesRun;
            }

            protected override void OnAutoRunChanged(bool on)
            {
                AutoRunSaid.Add(on);
            }

            protected override void OnMovementRefused(WeenieError error)
            {
                Refused.Add(error);
            }
        }

        [TestInitialize]
        public void SetUp()
        {
            rig = new ClientRig(900_000_000.0, 0x80040100);

            player = rig.Place(60.0f, new Human(), East);

            rig.World.PlayerObject = player;

            interp = new Recorder(rig.World);
            interp.NewPlayer(player, autonomousMovement: false);
        }

        [TestCleanup]
        public void TearDown()
        {
            // without the dat files SetUp ends before there is a rig
            rig?.Dispose();
        }

        [TestMethod]
        public void AKeyMovesThePlayerAndTheServerIsTold()
        {
            Assert.IsTrue(interp.ControlledByServer);

            var start = player.Position;

            Key(WalkForward, true);

            Assert.IsFalse(interp.ControlledByServer, "the key did not take control");
            Assert.AreEqual(1, interp.MoveToStates);
            Assert.AreEqual(WalkForward, interp.Forward);
            Assert.IsTrue(interp.Contact);
            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            Simulate(2.0);

            Assert.IsGreaterThan(2.0f, player.Position.Distance(start), "the player did not walk");

            Key(WalkForward, false);

            Assert.AreEqual(2, interp.MoveToStates);
            Assert.AreEqual(Ready, interp.Forward);

            Simulate(1.0);

            var stopped = player.Position;

            Simulate(1.0);

            Assert.IsLessThan(0.05f, player.Position.Distance(stopped), "the player did not stop");
        }

        [TestMethod]
        public void TheKeyPressedLastCounts()
        {
            Key(WalkForward, true);
            Key(WalkBackwards, true);

            Assert.AreEqual(WalkBackwards, interp.Forward);

            // the older key was let go: nothing changes, and the server hears the same again
            Key(WalkForward, false);

            Assert.AreEqual(WalkBackwards, interp.Forward);

            Key(WalkForward, true);
            Key(WalkForward, false);

            // the one before it is held still
            Assert.AreEqual(WalkBackwards, interp.Forward);

            Key(WalkBackwards, false);

            Assert.AreEqual(Ready, interp.Forward);

            // of three keys the newest that is still held counts
            Key(WalkForward, true);
            Key(WalkBackwards, true);
            Key(RunForward, true);
            Key(RunForward, false);

            Assert.AreEqual(WalkBackwards, interp.Forward);

            // a key that did not count is let go: the server hears the same again, once, and the motion is not started again
            var sent = interp.MoveToStates;
            var pending = player.GetMotionInterp().PendingMotions.Count;

            Key(WalkForward, false);

            Assert.AreEqual(sent + 1, interp.MoveToStates);
            Assert.AreEqual(WalkBackwards, interp.Forward);
            Assert.AreEqual(pending, player.GetMotionInterp().PendingMotions.Count);
        }

        [TestMethod]
        public void TheRunKeyRuns()
        {
            Key(WalkForward, true);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            var sent = interp.MoveToStates;

            Key(HoldRun, true);

            Assert.IsTrue(interp.HoldRun);
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
            Assert.AreEqual(HoldKey.Run, interp.HoldKey);
            Assert.AreEqual(sent + 1, interp.MoveToStates);

            Key(HoldRun, false);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
            Assert.AreEqual(HoldKey.None, interp.HoldKey);

            // with the option to run without the key, the key walks
            sent = interp.MoveToStates;

            interp.TogglesRun = true;
            interp.UpdateToggleRun();

            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
            Assert.AreEqual(sent + 1, interp.MoveToStates);

            Key(HoldRun, true);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void TheRunKeyOfAPlayerStandingStillTellsNothing()
        {
            Key(WalkForward, true);
            Key(WalkForward, false);

            Simulate(1.0);

            var sent = interp.MoveToStates;

            Key(HoldRun, true);

            Assert.AreEqual(sent, interp.MoveToStates);
            Assert.IsTrue(interp.HoldRun);
        }

        [TestMethod]
        public void TheSidestepKeyTurnsTheTurnKeysIntoSteps()
        {
            Key(HoldSidestep, true);

            Assert.IsTrue(interp.HoldSidestep);

            Key(TurnRight, true);

            Assert.AreEqual(0u, Interpreted().TurnCommand);
            Assert.AreEqual(SideStepRight, Interpreted().SideStepCommand);
            Assert.AreEqual(SideStepRight, Raw().SideStepCommand);

            // the sidestep key let go: the turn key held turns
            Key(HoldSidestep, false);

            Assert.AreEqual(TurnRight, Interpreted().TurnCommand);
            Assert.AreEqual(0u, Interpreted().SideStepCommand);

            Key(TurnRight, false);

            Assert.AreEqual(0u, Interpreted().TurnCommand);

            // to the left
            Key(HoldSidestep, true);
            Key(TurnLeft, true);

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(SideStepLeft, Raw().SideStepCommand);

            // As in the retail client, whatever applies the keys held ends that step: the turn key's step is started, and stopped
            // again because no sidestep key is held.
            interp.ApplyCurrentMovement();

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(0u, Raw().SideStepCommand);

            Key(TurnLeft, false);
            Key(HoldSidestep, false);

            // So the turn key first and the sidestep key second does not step.
            Key(TurnRight, true);

            Assert.AreEqual(TurnRight, Raw().TurnCommand);

            Key(HoldSidestep, true);

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(0u, Raw().SideStepCommand);
        }

        [TestMethod]
        public void AutoRunRunsUntilThePlayerWalksByItself()
        {
            var start = player.Position;

            Key(AutoRun, true);

            Assert.IsTrue(interp.AutoRun);
            Assert.IsFalse(interp.ControlledByServer);
            CollectionAssert.AreEqual(new[] { true }, interp.AutoRunSaid);
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);

            Simulate(2.0);

            Assert.IsGreaterThan(4.0f, player.Position.Distance(start), "the player did not run");

            Key(WalkForward, true);

            Assert.IsFalse(interp.AutoRun);
            CollectionAssert.AreEqual(new[] { true, false }, interp.AutoRunSaid);
            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            // the key again
            Key(WalkForward, false);
            Key(AutoRun, true);
            Key(AutoRun, true);

            Assert.IsFalse(interp.AutoRun);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void TheServerIsToldWhereThePlayerIsOnceASecond()
        {
            Key(WalkForward, true);

            Simulate(3.5);

            Assert.IsGreaterThanOrEqualTo(3, interp.Positions);
            Assert.IsLessThanOrEqualTo(4, interp.Positions);
            Assert.IsLessThan(3.5f, player.Position.Distance(interp.Position), "the place told is not where the player was within the last second");

            Key(WalkForward, false);

            Simulate(3.0);

            var told = interp.Positions;

            Assert.IsLessThan(0.01f, player.Position.Distance(interp.Position), "the place the player stopped at was not told");

            // a player standing still tells nothing more
            Simulate(3.0);

            Assert.AreEqual(told, interp.Positions);
        }

        [TestMethod]
        public void AJumpGathersPowerWhileItsKeyIsHeld()
        {
            Key(WalkForward, true);
            Key(WalkForward, false);

            Simulate(0.5);

            var sent = interp.MoveToStates;
            var ground = player.Position.Frame.Origin.Z;

            interp.CommenceJump();

            Assert.IsTrue(interp.JumpPending);
            Assert.AreEqual(sent + 1, interp.MoveToStates);
            Assert.IsTrue(interp.LongJump, "a jump from standing still is not a long jump");

            Simulate(0.5);

            interp.DoJump();

            Assert.IsFalse(interp.JumpPending);
            Assert.AreEqual(1, interp.Jumps);
            Assert.AreEqual(0.5f, interp.JumpExtent, 0.02f);
            Assert.AreEqual(0, interp.Refused.Count);

            var highest = ground;
            var positions = interp.Positions;

            for (var i = 0; i < 30; i++)
            {
                Simulate(1.0 / 30);

                if (!ClientRig.IsOnTheGround(player))
                    Assert.AreEqual(positions, interp.Positions, "a player in the air told where it is");

                highest = System.Math.Max(highest, player.Position.Frame.Origin.Z);
            }

            Assert.IsGreaterThan(ground + 0.5f, highest, "the player did not leave the ground");

            Simulate(3.0);

            Assert.IsTrue(ClientRig.IsOnTheGround(player), "the player did not come down");

            // a jump without a charge is none
            interp.DoJump();

            Assert.AreEqual(1, interp.Jumps);
        }

        [TestMethod]
        public void AJumpThePlayerCannotPayForIsRefused()
        {
            ((Human)player.WeenieObj).CanPayForAJump = false;

            interp.CommenceJump();

            Simulate(0.3);

            interp.DoJump();

            Assert.AreEqual(0, interp.Jumps);
            CollectionAssert.AreEqual(new[] { WeenieError.GeneralMovementFailure }, interp.Refused);
            Assert.IsFalse(interp.JumpPending);
            Assert.IsTrue(ClientRig.IsOnTheGround(player));
        }

        [TestMethod]
        public void TheKeysHeldTakeOverWhenTheServerIsDone()
        {
            Key(WalkForward, true);

            Simulate(0.5);

            // the server moves the player
            var goal = rig.Ahead(player, 25.0f);

            Assert.IsTrue(player.AcceptMovement(1, 0, autonomous: false));

            interp.LoseControlToServer();
            player.ApplyMoveToPosition((uint)MotionCommand.NonCombat, goal, new MovementParameters(), 1.0f);

            Assert.IsTrue(interp.ControlledByServer);
            Assert.IsTrue(player.IsMovingTo());

            var sent = interp.MoveToStates;
            var whileMoving = 0;
            var nothingPending = 0;

            for (var i = 0; i < 900 && interp.ControlledByServer; i++)
            {
                Simulate(ClientRig.Tick);

                if (player.IsMovingTo())
                {
                    whileMoving++;

                    if (!player.MotionsPending())
                        nothingPending++;

                    Assert.IsTrue(interp.ControlledByServer, "control was taken back during the server's move");
                }
            }

            Assert.IsGreaterThan(10, whileMoving);
            Assert.IsGreaterThan(0, nothingPending, "the move was never without a motion that is under way");
            Assert.IsFalse(interp.ControlledByServer, "control was not taken back");
            Assert.IsFalse(player.IsMovingTo());
            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            // a key let go while the server has the player is only forgotten
            interp.LoseControlToServer();

            sent = interp.MoveToStates;

            Key(WalkForward, false);

            Assert.AreEqual(sent, interp.MoveToStates);
            Assert.IsTrue(interp.ControlledByServer);

            Simulate(0.5);

            Assert.IsTrue(interp.ControlledByServer, "control was taken back with no key held");
        }

        [TestMethod]
        public void AnActionStopsThePlayerAndIsCounted()
        {
            Key(WalkForward, true);
            Key(Wave, true);

            Assert.AreEqual(0, interp.Refused.Count);
            CollectionAssert.AreEqual(new[] { 1 }, interp.ActionStamps);
            CollectionAssert.AreEqual(new[] { true }, interp.ActionsByThePlayer);
            Assert.AreEqual(Ready, interp.Forward, "the player still walks");

            Simulate(0.1);

            Key(Wave, true);

            CollectionAssert.Contains(interp.ActionStamps, 2);
        }

        [TestMethod]
        public void ADeadPlayerDoesNotMove()
        {
            player.GetMotionInterp().InterpretedState.ForwardCommand = (uint)MotionCommand.Dead;

            Key(WalkForward, true);

            Assert.IsTrue(interp.ControlledByServer);
            Assert.AreEqual(Ready, interp.Forward);

            // and the key is forgotten
            player.GetMotionInterp().InterpretedState.ForwardCommand = Ready;

            Simulate(0.5);

            Assert.IsTrue(interp.ControlledByServer);
        }

        [TestMethod]
        public void ADisabledInterpreterTakesNoKeys()
        {
            Key(WalkForward, true);

            interp.Disable();

            Assert.IsFalse(interp.IsActive());
            Assert.AreEqual(Ready, interp.Forward);

            var sent = interp.MoveToStates;

            Key(WalkForward, true);

            Assert.AreEqual(sent, interp.MoveToStates);

            interp.Enable();

            Key(WalkForward, true);

            Assert.AreEqual(WalkForward, interp.Forward);
        }

        [TestMethod]
        public void WhileTheMouseLooksAroundTheTurnKeysStepSideways()
        {
            // without the option the button is not the interpreter's, and the turn keys turn
            interp.MouseLookActive = true;

            Assert.IsFalse(interp.HandleSelectLeft(true));
            Assert.IsTrue(interp.MouseLeftDown);
            Assert.IsFalse(interp.HandleSelectLeft(false));
            Assert.IsFalse(interp.MouseLeftDown);

            Key(TurnRight, true);

            Assert.AreEqual(TurnRight, Interpreted().TurnCommand);
            Assert.AreEqual(0u, Interpreted().SideStepCommand);

            Key(TurnRight, false);

            interp.UseMouseTurning = true;

            Key(TurnRight, true);

            Assert.AreEqual(0u, Interpreted().TurnCommand);
            Assert.AreEqual(SideStepRight, Interpreted().SideStepCommand);

            Key(TurnRight, false);

            Assert.AreEqual(0u, Interpreted().SideStepCommand);

            Key(TurnLeft, true);

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(SideStepLeft, Raw().SideStepCommand);

            Key(TurnLeft, false);

            Assert.AreEqual(0u, Raw().SideStepCommand);

            // the left button walks
            var sent = interp.MoveToStates;

            Assert.IsTrue(interp.HandleSelectLeft(true));
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
            Assert.AreEqual(sent + 1, interp.MoveToStates);

            Assert.IsTrue(interp.HandleSelectLeft(false));
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void TheInterpreterTurnsThePlayerToAHeading()
        {
            Key(WalkForward, true);
            Key(WalkForward, false);

            Assert.IsTrue(interp.TurnToHeading(200.0f, run: false));

            Simulate(6.0);

            Assert.AreEqual(200.0f, player.GetHeading(), 0.5f);

            interp.Disable();

            Assert.IsFalse(interp.TurnToHeading(10.0f, run: false));
        }

        [TestMethod]
        public void ANewPlayerIsTheServersUnlessItMovesItself()
        {
            Assert.IsTrue(new Recorder(rig.World).ControlledByServer);

            Key(AutoRun, true);

            Assert.IsTrue(interp.AutoRun);

            interp.NewPlayer(player, autonomousMovement: false);

            Assert.IsTrue(interp.ControlledByServer);
            Assert.IsFalse(interp.AutoRun);

            Key(WalkForward, true);

            interp.NewPlayer(player, autonomousMovement: true);

            Assert.IsFalse(interp.ControlledByServer);
            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void AtAutonomyLevel0TheServerIsAskedForEveryMotion()
        {
            Assert.IsFalse(interp.UsePositionFromServer());
            Assert.IsFalse(interp.SetAutonomyLevel(3));
            Assert.AreEqual(2u, interp.AutonomyLevel);

            // the player has control when the level changes
            Key(TurnRight, true);
            Key(TurnRight, false);

            Assert.IsFalse(interp.ControlledByServer);

            Assert.IsTrue(interp.SetAutonomyLevel(0));
            Assert.AreEqual(0u, interp.AutonomyLevel);
            CollectionAssert.AreEqual(new[] { 0u }, interp.AutonomyLevels);
            Assert.IsTrue(interp.UsePositionFromServer());

            // at this level there is no control to lose
            interp.LoseControlToServer();

            Assert.IsFalse(interp.ControlledByServer);

            var sent = interp.MoveToStates;

            Key(WalkForward, true);
            Key(WalkForward, false);
            Key(HoldRun, true);
            Key(HoldRun, false);
            Key(Jump, true);
            Key(Jump, false);

            CollectionAssert.AreEqual(
                new[]
                {
                    $"do {WalkForward:X8} 1 Invalid", $"stop {WalkForward:X8} Invalid", $"do {HoldRun:X8} 1 Invalid", $"stop {HoldRun:X8} Invalid", "jump 0",
                },
                interp.Asked);

            // the player's object was not moved, and the server was told of no movement
            Assert.AreEqual(sent, interp.MoveToStates);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
            Assert.AreEqual(0, interp.Jumps);
        }

        [TestMethod]
        public void OnlyAtAutonomyLevel2IsTheServerToldWhereThePlayerIs()
        {
            Simulate(0.1);

            var told = interp.Positions;

            Assert.IsTrue(interp.SetAutonomyLevel(1));

            // at level 1 the client moves the player itself
            Key(WalkForward, true);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
            Assert.AreEqual(1, interp.MoveToStates);

            Simulate(3.0);

            Assert.AreEqual(told, interp.Positions);
        }

        [TestMethod]
        public void DisablingLetsGoOfTheRunKeyAndLeavesTheServersMoveAlone()
        {
            Key(HoldRun, true);
            Key(WalkForward, true);

            Assert.IsTrue(interp.HoldRun);

            interp.LoseControlToServer();

            var sent = interp.MoveToStates;

            interp.Disable();

            Assert.IsFalse(interp.HoldRun);
            Assert.AreEqual(sent, interp.MoveToStates, "the server was told of a movement while it had the player");
        }

        [TestMethod]
        public void TheServerTakingControlEndsAutoRunAndAJump()
        {
            Key(AutoRun, true);

            interp.CommenceJump();

            Assert.IsTrue(interp.AutoRun);
            Assert.IsTrue(interp.JumpPending);

            interp.LoseControlToServer();

            Assert.IsTrue(interp.ControlledByServer);
            Assert.IsFalse(interp.AutoRun);
            Assert.IsFalse(interp.JumpPending);
        }

        [TestMethod]
        public void TakingControlEndsTheWalkToWhereTheServerHasThePlayer()
        {
            Simulate(0.1);

            Assert.IsTrue(player.MoveOrTeleport(rig.Ahead(player, 2.0f), 0, contact: true));
            Assert.IsTrue(player.IsInterpolating());

            Key(WalkForward, true);

            Assert.IsFalse(player.IsInterpolating(), "the player is still walked to where the server had it");
        }

        [TestMethod]
        public void TheRunKeyHeldCountsAgainWhenTheServerIsDone()
        {
            Key(HoldRun, true);
            Key(WalkForward, true);

            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);

            // the server has the player, and has it walk
            interp.LoseControlToServer();

            player.GetMotionInterp().SetHoldRun(false, true);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            for (var i = 0; i < 300 && interp.ControlledByServer; i++)
                Simulate(ClientRig.Tick);

            Assert.IsFalse(interp.ControlledByServer, "control was not taken back");
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void AWindowThatLosesTheKeyboardLetsGoOfEveryKey()
        {
            Key(HoldRun, true);
            Key(WalkForward, true);
            Key(TurnRight, true);

            interp.CommenceJump();

            Assert.IsTrue(interp.JumpPending);

            var sent = interp.MoveToStates;

            interp.LoseKeyboardFocus();

            Assert.IsFalse(interp.HoldRun);
            Assert.IsFalse(interp.JumpPending);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
            Assert.AreEqual(0u, Interpreted().TurnCommand);
            Assert.AreEqual(sent + 1, interp.MoveToStates);
            Assert.AreEqual(Ready, interp.Forward);

            // what the mouse holds stays held
            interp.HandleMouseMovementCommand(WalkForward, true, 1.0f, holdRun: false);
            interp.LoseKeyboardFocus();

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void ATeleportEndsAutoRun()
        {
            Key(AutoRun, true);

            var sent = interp.MoveToStates;

            interp.PlayerTeleported();

            Assert.IsFalse(interp.AutoRun);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
            Assert.AreEqual(sent + 1, interp.MoveToStates);
        }

        [TestMethod]
        public void AnExhaustedPlayersObjectAsksAgainHowFastItRuns()
        {
            Key(HoldRun, true);
            Key(WalkForward, true);

            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
            Assert.AreEqual(1.0f, Interpreted().ForwardSpeed);

            ((Human)player.WeenieObj).RunRate = 0.5f;

            interp.HandleExhaustion();

            Assert.AreEqual(0.5f, Interpreted().ForwardSpeed);
        }

        [TestMethod]
        public void TheAutoRunKeyTellsTheServerAndCarriesItsSpeed()
        {
            Key(TurnRight, true);
            Key(TurnRight, false);

            Assert.IsFalse(interp.ControlledByServer);

            var sent = interp.MoveToStates;

            interp.HandleKeyboardCommand(AutoRun, true, 0.5f);

            Assert.IsTrue(interp.AutoRun);
            Assert.AreEqual(0.5f, interp.AutoRunSpeed);
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
            Assert.AreEqual(sent + 1, interp.MoveToStates);
            Assert.AreEqual(0.5f, interp.ForwardSpeed);

            // a key that walks is held, then auto run: the key let go does not end the run
            Key(AutoRun, true);
            Key(WalkForward, true);
            Key(WalkBackwards, true);
            Key(AutoRun, true);

            Assert.IsTrue(interp.AutoRun);
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);

            Key(WalkBackwards, false);

            Assert.IsTrue(interp.AutoRun);
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void ACommandOfTheUserInterfaceIsNoMotion()
        {
            Key(MouseLook, true);

            Assert.IsTrue(interp.ControlledByServer);
            Assert.AreEqual(0, interp.MoveToStates);

            // nor is the jump key: a jump is charged and done by its own calls
            Key(TurnRight, true);
            Key(TurnRight, false);

            var sent = interp.MoveToStates;

            Key(Jump, true);
            Key(Jump, false);

            Assert.AreEqual(sent, interp.MoveToStates);
            Assert.AreEqual(0, interp.Refused.Count);
            Assert.IsFalse(interp.JumpPending);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void TheMouseWalksOrRunsThePlayerByItself()
        {
            interp.HandleMouseMovementCommand(WalkForward, true, 1.0f, holdRun: true);

            Assert.IsFalse(interp.ControlledByServer);
            Assert.AreEqual(1, interp.MoveToStates);
            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);

            // the run key is not held for it
            Assert.AreEqual(HoldKey.None, Raw().CurrentHoldKey);

            // what applies the commands held keeps the mouse's word on running
            interp.ApplyCurrentMovement();

            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);

            // asked again, the mouse still holds one command
            interp.HandleMouseMovementCommand(WalkForward, true, 1.0f, holdRun: false);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            interp.HandleMouseMovementCommand(WalkForward, false, 1.0f, holdRun: false);

            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
            Assert.AreEqual(3, interp.MoveToStates);

            // a key pressed after the mouse counts, and still does when the mouse lets go
            interp.HandleMouseMovementCommand(WalkForward, true, 1.0f, holdRun: false);

            Key(WalkBackwards, true);

            interp.HandleMouseMovementCommand(WalkForward, false, 1.0f, holdRun: false);

            Assert.AreEqual(WalkBackwards, Raw().ForwardCommand);

            Key(WalkBackwards, false);

            Assert.AreEqual(Ready, Raw().ForwardCommand);

            // a disabled interpreter takes nothing from the mouse either
            interp.Disable();

            var sent = interp.MoveToStates;

            interp.HandleMouseMovementCommand(WalkForward, true, 1.0f, holdRun: true);

            Assert.AreEqual(sent, interp.MoveToStates);
            Assert.AreEqual(Ready, Raw().ForwardCommand);
        }

        [TestMethod]
        public void APlayerThatSatDownStaysDownUntilItWalks()
        {
            Key(Sitting, true);

            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);

            // the key let go changes nothing, nor does what applies the keys held
            Key(Sitting, false);

            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);

            interp.ApplyCurrentMovement();

            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);

            // a turn key does not get the player up by itself
            Key(TurnRight, true);

            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);

            Key(TurnRight, false);

            // a key that walks does, and when it is let go the player stands
            Key(Sitting, true);
            Key(WalkForward, true);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            Key(WalkForward, false);

            Assert.AreEqual(Ready, Interpreted().ForwardCommand);

            // auto run gets the player up too, and its end leaves the player standing
            Key(Sitting, true);
            Key(AutoRun, true);

            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);

            Key(AutoRun, true);

            Assert.AreEqual(Ready, Interpreted().ForwardCommand);

            // sitting down ends auto run
            Key(AutoRun, true);
            Key(Sitting, true);

            Assert.IsFalse(interp.AutoRun);
            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);

            // The server walks the player that sat down. The next key takes control, and ends that walk though it is no key that walks.
            Assert.IsTrue(player.AcceptMovement(1, 0, autonomous: false));

            interp.LoseControlToServer();

            player.ApplyInterpretedMovement(NonCombat, new global::ACE.Physics.Common.InterpretedMotionState { ForwardCommand = WalkForward }, 0, false);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);

            Key(TurnRight, true);

            Assert.IsFalse(interp.ControlledByServer);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void StoppingCompletelyLetsGoOfEverything()
        {
            Key(AutoRun, true);
            Key(TurnRight, true);

            var sent = interp.MoveToStates;

            Assert.IsTrue(interp.StopCompletely());

            Assert.IsFalse(interp.AutoRun);
            Assert.AreEqual(sent + 1, interp.MoveToStates);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
            Assert.AreEqual(0u, Interpreted().TurnCommand);

            // the keys are forgotten
            interp.ApplyCurrentMovement();

            Assert.AreEqual(0u, Interpreted().TurnCommand);

            Key(WalkForward, true);

            Assert.IsTrue(interp.StopCompletely());

            interp.ApplyCurrentMovement();

            Assert.AreEqual(Ready, Interpreted().ForwardCommand);

            // while the server has the player, only the server stops it
            Key(WalkForward, true);

            interp.LoseControlToServer();

            sent = interp.MoveToStates;

            Assert.IsTrue(interp.MaybeStopCompletely());
            Assert.AreEqual(sent, interp.MoveToStates);
            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void ATurnTheMouseBeganIsStopped()
        {
            Key(TurnRight, true);

            Assert.AreEqual(TurnRight, Raw().TurnCommand);

            interp.StopDrift();

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(0u, Interpreted().TurnCommand);

            Key(TurnRight, false);
            Key(TurnLeft, true);

            Assert.AreEqual(TurnLeft, Raw().TurnCommand);

            interp.StopDrift();

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(0u, Interpreted().TurnCommand);
        }

        [TestMethod]
        public void ATurnToAHeadingIsFasterAtARun()
        {
            Key(WalkForward, true);
            Key(WalkForward, false);

            // each turn begins at rest
            Simulate(2.0);

            var walking = FramesToTurnTo(player.GetHeading() + 170.0f, run: false);

            Simulate(2.0);

            var running = FramesToTurnTo(player.GetHeading() + 170.0f, run: true);

            Assert.IsGreaterThan(30, running);
            Assert.AreEqual(walking / 1.5, running, walking * 0.1, $"a turn at a run took {running} frames, at a walk {walking}");
        }

        private int FramesToTurnTo(float heading, bool run)
        {
            if (heading >= 360.0f)
                heading -= 360.0f;

            Assert.IsTrue(interp.TurnToHeading(heading, run));
            Assert.IsTrue(player.IsMovingTo());

            var frames = 0;

            while (player.IsMovingTo() && frames < 1200)
            {
                Simulate(ClientRig.Tick);

                frames++;
            }

            Assert.AreEqual(heading, player.GetHeading(), 0.5f);

            return frames;
        }

        [TestMethod]
        public void TheSidestepKeysStepWhileTheyAreHeld()
        {
            Key(WalkForward, true);
            Key(SideStepRight, true);

            Assert.AreEqual(SideStepRight, Raw().SideStepCommand);

            interp.ApplyCurrentMovement();

            Assert.AreEqual(SideStepRight, Raw().SideStepCommand);
            Assert.AreEqual(WalkForward, Raw().ForwardCommand);

            Key(SideStepRight, false);

            Assert.AreEqual(0u, Raw().SideStepCommand);
            Assert.AreEqual(WalkForward, Raw().ForwardCommand);
        }

        [TestMethod]
        public void AKeyCarriesItsSpeedAndARefusalIsTold()
        {
            interp.HandleKeyboardCommand(WalkForward, true, 0.5f);

            Assert.AreEqual(0.5f, interp.ForwardSpeed);

            Key(WalkForward, false);

            // in a combat stance a player cannot crouch
            Assert.AreEqual(WeenieError.None, player.DoMotion(HandCombat, new MovementParameters()));
            Assert.AreEqual(HandCombat, Interpreted().CurrentStyle);

            Key(Crouch, true);

            CollectionAssert.AreEqual(new[] { WeenieError.CantCrouchInCombat }, interp.Refused);
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void ControlIsNotTakenBackWhileAMotionOfTheServersIsUnderWay()
        {
            Key(WalkForward, true);

            Simulate(0.5);

            // the server has the player wave
            interp.LoseControlToServer();

            player.StopCompletely(true);

            Assert.AreEqual(WeenieError.None, player.DoMotion(Wave, new MovementParameters()));
            Assert.IsTrue(player.MotionsPending());

            var frames = 0;

            for (; frames < 600 && interp.ControlledByServer; frames++)
            {
                Simulate(ClientRig.Tick);

                if (player.MotionsPending() && !interp.ControlledByServer)
                    Assert.AreEqual(WalkForward, Interpreted().ForwardCommand, "control was taken back before the wave was done");
            }

            Assert.IsGreaterThan(20, frames, "the wave took no time");
            Assert.IsFalse(interp.ControlledByServer, "control was not taken back");
            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void AChangeOfCellIsToldAtOnce()
        {
            Simulate(0.1);

            Key(WalkForward, true);

            var cell = player.Position.Cell;
            var crossed = false;
            var sinceTold = 0;

            for (var i = 0; i < 900 && !crossed; i++)
            {
                var told = interp.Positions;

                Simulate(ClientRig.Tick);

                if (player.Position.Cell != cell)
                {
                    crossed = true;

                    // not the position that is due once a second
                    Assert.IsLessThan(50, sinceTold, "the walk to the next cell says nothing: a position was due anyway");

                    Assert.AreEqual(told + 1, interp.Positions, "the new cell was not told at once");
                    Assert.AreEqual(player.Position.Cell, interp.Position.Cell);
                }

                sinceTold = interp.Positions == told ? sinceTold + 1 : 0;
            }

            Assert.IsTrue(crossed, "the player did not reach the next cell");
        }

        [TestMethod]
        public void AMovementToldPutsOffTheNextPosition()
        {
            Simulate(0.1);

            var told = interp.Positions;

            Key(WalkForward, true);

            Simulate(0.9);

            Assert.AreEqual(told, interp.Positions);

            // the server is told of a movement
            Key(HoldRun, true);
            Key(HoldRun, false);

            Simulate(0.5);

            Assert.AreEqual(told, interp.Positions, "a position was told less than a second after a movement");

            Simulate(0.7);

            Assert.AreEqual(told + 1, interp.Positions);
        }

        [TestMethod]
        public void AMovementInTheAirIsToldAsOne()
        {
            Key(TurnRight, true);
            Key(TurnRight, false);

            Assert.IsTrue(interp.Contact);

            interp.CommenceJump();

            Simulate(0.4);

            interp.DoJump();

            Simulate(0.2);

            Assert.IsFalse(ClientRig.IsOnTheGround(player), "the player did not leave the ground");

            Key(TurnRight, true);

            Assert.IsFalse(interp.Contact);

            Key(TurnRight, false);
        }

        [TestMethod]
        public void APositionIsToldOnlyFromAPlaceOnTheGround()
        {
            Simulate(0.1);

            var told = interp.Positions;

            interp.SendPositionEvent();

            Assert.AreEqual(told + 1, interp.Positions);

            // in touch with something that cannot be walked on
            player.TransientState &= ~TransientStateFlags.OnWalkable;

            interp.SendPositionEvent();

            Assert.AreEqual(told + 1, interp.Positions);

            player.TransientState |= TransientStateFlags.OnWalkable;

            // a place that is none
            var place = player.Position;

            player.Position.Frame.Orientation = default;

            interp.SendPositionEvent();

            Assert.AreEqual(told + 1, interp.Positions);

            player.Position = place;

            interp.SendPositionEvent();

            Assert.AreEqual(told + 2, interp.Positions);
        }

        [TestMethod]
        public void AJumpIsChargedOnceAndHasALeastAndAMost()
        {
            Key(TurnRight, true);
            Key(TurnRight, false);

            var sent = interp.MoveToStates;

            interp.CommenceJump();

            Assert.IsTrue(player.GetMotionInterp().StandingLongJump);

            Simulate(0.5);

            // the key again: the charge goes on
            interp.CommenceJump();

            Assert.AreEqual(sent + 1, interp.MoveToStates);

            Simulate(0.25);

            interp.DoJump();

            Assert.AreEqual(1, interp.Jumps);
            Assert.AreEqual(0.75f, interp.JumpExtent, 0.03f);

            Simulate(4.0);

            Assert.IsTrue(ClientRig.IsOnTheGround(player));

            // no time to gather power: the least there is
            interp.CommenceJump();
            interp.DoJump();

            Assert.AreEqual(2, interp.Jumps);
            Assert.AreEqual(0.001f, interp.JumpExtent);

            Simulate(4.0);

            // and no more is gathered after a second
            interp.CommenceJump();

            Simulate(1.5);

            interp.DoJump();

            Assert.AreEqual(3, interp.Jumps);
            Assert.AreEqual(1.0f, interp.JumpExtent);

            Simulate(4.0);

            // a charge that is dropped
            interp.CommenceJump();

            Assert.IsTrue(interp.JumpPending);
            Assert.IsTrue(player.GetMotionInterp().StandingLongJump);

            interp.FinishJump();

            Assert.IsFalse(interp.JumpPending);
            Assert.IsFalse(player.GetMotionInterp().StandingLongJump);
        }

        [TestMethod]
        public void AJumpFromAPositionThatAllowsNoneIsNotCharged()
        {
            Key(Sitting, true);

            var sent = interp.MoveToStates;

            interp.CommenceJump();

            Assert.IsFalse(interp.JumpPending);
            CollectionAssert.AreEqual(new[] { WeenieError.YouCantJumpFromThisPosition }, interp.Refused);
            Assert.AreEqual(sent, interp.MoveToStates);
        }

        [TestMethod]
        public void WithAWeaponInEachHandAJumpIsChargedSooner()
        {
            Assert.AreEqual(WeenieError.None, player.DoMotion(DualWieldCombat, new MovementParameters()));
            Assert.AreEqual(DualWieldCombat, Interpreted().CurrentStyle);

            Simulate(2.0);

            interp.CommenceJump();

            Assert.IsTrue(interp.JumpPending);

            Simulate(0.4);

            interp.DoJump();

            Assert.AreEqual(1, interp.Jumps);
            Assert.AreEqual(0.5f, interp.JumpExtent, 0.04f);
        }

        [TestMethod]
        public void TheMouseLookTakesTheTurnKeysAndGivesThemBack()
        {
            interp.UseMouseTurning = true;

            // a turn key is held when the mouse begins to look around: it steps from then on
            Key(TurnRight, true);

            Assert.AreEqual(TurnRight, Raw().TurnCommand);

            interp.MouseLookActive = true;
            interp.HandleMouseMovementCommand(MouseLook, true, 1.0f, holdRun: false);

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(SideStepRight, Raw().SideStepCommand);

            // the mouse lets go: the key turns again
            interp.MouseLookActive = false;
            interp.MovePlayer(MouseLook, false, 1.0f, true, false);

            Assert.AreEqual(TurnRight, Raw().TurnCommand);
            Assert.AreEqual(0u, Raw().SideStepCommand);

            Key(TurnRight, false);

            Assert.AreEqual(0u, Raw().TurnCommand);

            // the same to the left
            Key(TurnLeft, true);

            interp.MouseLookActive = true;
            interp.HandleMouseMovementCommand(MouseLook, true, 1.0f, holdRun: false);

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(SideStepLeft, Raw().SideStepCommand);

            interp.MouseLookActive = false;
            interp.MovePlayer(MouseLook, false, 1.0f, true, false);

            Assert.AreEqual(TurnLeft, Raw().TurnCommand);
            Assert.AreEqual(0u, Raw().SideStepCommand);

            Key(TurnLeft, false);

            // a turn that is under way when the mouse looks around ends with the next key
            Key(TurnRight, true);

            interp.MouseLookActive = true;

            Key(WalkForward, true);

            Assert.AreEqual(0u, Raw().TurnCommand);
            Assert.AreEqual(WalkForward, Raw().ForwardCommand);

            Key(WalkForward, false);
            Key(TurnRight, false);
        }

        [TestMethod]
        public void TheMouseLookWalksWhenTheLeftButtonIsDownAndTakesControl()
        {
            interp.UseMouseTurning = true;

            // the button went down before the mouse began to look around
            Assert.IsFalse(interp.HandleSelectLeft(true));

            interp.MouseLookActive = true;
            interp.HandleMouseMovementCommand(MouseLook, true, 1.0f, holdRun: true);

            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);

            Assert.IsTrue(interp.HandleSelectLeft(false));
            Assert.AreEqual(Ready, Interpreted().ForwardCommand);

            // a motion asked for while the mouse looks around takes control from the server
            interp.LoseControlToServer();
            interp.MovePlayer(TurnRight, true, 1.0f, false, false);

            Assert.IsFalse(interp.ControlledByServer);
        }

        [TestMethod]
        public void AKeyOfAPlayerThatHasControlLeavesTheWalkToWhereTheServerHasIt()
        {
            Simulate(0.1);

            // at this level the client moves the player and takes its place from the server
            Assert.IsTrue(interp.SetAutonomyLevel(1));

            Key(TurnRight, true);
            Key(TurnRight, false);

            Assert.IsFalse(interp.ControlledByServer);

            Assert.IsTrue(player.MoveOrTeleport(rig.Ahead(player, 2.0f), 0, contact: true));
            Assert.IsTrue(player.IsInterpolating());

            Key(WalkForward, true);

            Assert.IsTrue(player.IsInterpolating(), "a key ended the walk to where the server has the player");
        }

        [TestMethod]
        public void TheMouseLeavesTheRunKeyAsItIs()
        {
            Key(HoldRun, true);

            Assert.AreEqual(HoldKey.Run, Raw().CurrentHoldKey);

            // the mouse walks
            interp.HandleMouseMovementCommand(WalkForward, true, 1.0f, holdRun: false);

            Assert.AreEqual(WalkForward, Interpreted().ForwardCommand);
            Assert.AreEqual(HoldKey.Run, Raw().CurrentHoldKey);

            interp.HandleMouseMovementCommand(WalkForward, false, 1.0f, holdRun: false);

            Assert.AreEqual(HoldKey.Run, Raw().CurrentHoldKey);

            // and the keys still run
            Key(WalkForward, true);

            Assert.AreEqual(RunForward, Interpreted().ForwardCommand);
        }

        [TestMethod]
        public void NewGroundUnderThePlayerIsToldAtOnce()
        {
            Simulate(0.1);

            interp.SendPositionEvent();

            var told = interp.Positions;

            interp.UseTime();

            Assert.AreEqual(told, interp.Positions);

            // the player stands on other ground, though it is where it was
            player.ContactPlane = new System.Numerics.Plane(Vector3.Normalize(new Vector3(0.1f, 0, 1.0f)), player.ContactPlane.D);

            interp.UseTime();

            Assert.AreEqual(told + 1, interp.Positions);

            interp.UseTime();

            Assert.AreEqual(told + 1, interp.Positions);
        }

        [TestMethod]
        public void AKeyLetGoWhileThePlayerSitsIsOnlyForgotten()
        {
            Key(WalkForward, true);
            Key(WalkBackwards, true);
            Key(Sitting, true);

            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);

            var sent = interp.MoveToStates;

            // the key that counted is let go: the server is told, and the key before it does not get the player up
            Key(WalkBackwards, false);

            Assert.AreEqual(sent + 1, interp.MoveToStates);
            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);

            Key(WalkForward, false);

            Assert.AreEqual(Sitting, Interpreted().ForwardCommand);
        }

        private void Key(uint command, bool start)
        {
            interp.HandleKeyboardCommand(command, start);
        }

        private RawMotionState Raw()
        {
            return player.InqRawMotionState();
        }

        private void Simulate(double seconds)
        {
            rig.Simulate(seconds, interp.UseTime);
        }

        private global::ACE.Physics.Common.InterpretedMotionState Interpreted()
        {
            return player.InqInterpretedMotionState();
        }
    }
}
