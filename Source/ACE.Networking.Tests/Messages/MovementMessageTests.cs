using System;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameActions;
using ACE.Networking.Common.Messages.GameMessages;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Tests.Messages
{
    [TestClass]
    public class MovementMessageTests
    {
        private static readonly WorldPosition Place = new WorldPosition(0xA9B40019, new Vector3(84.5f, 7.25f, 94.005f), new Quaternion(0, 0, 0.6f, 0.8f));

        [TestMethod]
        public void UpdatePosition_LeavesOutWhatIsZeroOrNull()
        {
            // Standing still on the ground, turned about the upright axis only: W and Z are sent, X and Y are not
            var standing = new GameMessageUpdatePosition(0x50000001, Place, null, null, IsGrounded: true, 1, 2, 3, 4);
            var written = WriteFields(standing);

            // The id, the flags, the cell, the place, two parts of the orientation and four sequences
            Assert.HasCount(4 + 4 + 4 + 12 + 8 + 8, written);
            Assert.AreEqual((uint)(UpdatePositionFlag.Contact | UpdatePositionFlag.ZeroQx | UpdatePositionFlag.ZeroQy), BitConverter.ToUInt32(written, 4));
            Assert.AreEqual(standing, Read(written));

            // In the air with a velocity and a placement, and no part of the orientation zero
            var turned = new WorldPosition(Place.Cell, Place.Frame.Origin, new Quaternion(0.5f, 0.5f, 0.5f, 0.5f));
            var flying = new GameMessageUpdatePosition(0x50000001, turned, new Vector3(1, 2, 3), Placement.Resting, IsGrounded: false, 1, 2, 3, 4);

            written = WriteFields(flying);

            Assert.HasCount(4 + 4 + 4 + 12 + 16 + 12 + 4 + 8, written);
            Assert.AreEqual((uint)(UpdatePositionFlag.Velocity | UpdatePositionFlag.Placement), BitConverter.ToUInt32(written, 4));
            Assert.AreEqual(flying, Read(written));

            // A velocity of zero is sent when it is given, and so is the first placement
            var given = new GameMessageUpdatePosition(0x50000001, turned, Vector3.Zero, Placement.Default, IsGrounded: false, 1, 2, 3, 4);

            Assert.HasCount(4 + 4 + 4 + 12 + 16 + 12 + 4 + 8, WriteFields(given));
            Assert.AreEqual(given, Read(WriteFields(given)));

            // No orientation at all
            var none = new GameMessageUpdatePosition(0x50000001, new WorldPosition(Place.Cell, Place.Frame.Origin, default), null, null, IsGrounded: false, 1, 2, 3, 4);

            written = WriteFields(none);

            Assert.HasCount(4 + 4 + 4 + 12 + 8, written);
            Assert.AreEqual((uint)(UpdatePositionFlag.ZeroQw | UpdatePositionFlag.ZeroQx | UpdatePositionFlag.ZeroQy | UpdatePositionFlag.ZeroQz), BitConverter.ToUInt32(written, 4));
            Assert.AreEqual(none, Read(written));
        }

        [TestMethod]
        public void MoveToState_SendsOnlyWhatDiffersFromStandingStill()
        {
            // Standing still: the flags alone, all zero
            var still = new GameActionMoveToState(default, Place, 1, 2, 3, 4, Contact: true, StandingLongJump: false);
            var written = WriteFields(still);

            Assert.HasCount(4 + 32 + 8 + 4, written);
            Assert.AreEqual(0u, BitConverter.ToUInt32(written, 0));
            Assert.AreEqual(1, written[44]);

            // Running forward while turning, with two emotes to play
            var state = new RawMotionState
            {
                CurrentHoldKey = HoldKey.Run,
                ForwardCommand = MotionCommand.WalkForward,
                ForwardSpeed = 2.5f,
                TurnCommand = MotionCommand.TurnRight,
                Commands = new[] { new MotionItem(MotionCommand.Wave, 7, true, 1f), new MotionItem(MotionCommand.BowDeep, 8, false, 1.5f) },
            };

            Assert.IsTrue(state.HasMovement);
            Assert.IsFalse(default(RawMotionState).HasMovement);

            var running = new GameActionMoveToState(state, Place, 1, 2, 3, 4, Contact: true, StandingLongJump: true);

            written = WriteFields(running);

            Assert.HasCount(4 + 16 + 16 + 32 + 8 + 4, written);

            // Two actions above the 11 bits of flags
            var flags = RawMotionFlags.CurrentHoldKey | RawMotionFlags.ForwardCommand | RawMotionFlags.ForwardSpeed | RawMotionFlags.TurnCommand;

            Assert.AreEqual((uint)flags | (2u << 11), BitConverter.ToUInt32(written, 0));
            Assert.AreEqual(3, written[written.Length - 4]);

            var reader = new MessageReader(written);

            Assert.IsTrue(GameActionMoveToState.TryRead(ref reader, out var back));
            Assert.AreEqual(0, reader.Remaining);
            Assert.AreEqual(running with { State = default }, back with { State = default });
            Assert.AreEqual(state with { Commands = null }, back.State with { Commands = null });
            Assert.IsNull(back.State.SidestepCommand);
            CollectionAssert.AreEqual(state.Commands.ToArray(), back.State.Commands.ToArray());

            // A count of actions that the message can't hold is refused before anything is made for it
            BitConverter.TryWriteBytes(written.AsSpan(0, 4), (uint)flags | (0x1FFFFFu << 11));

            reader = new MessageReader(written);

            Assert.IsFalse(GameActionMoveToState.TryRead(ref reader, out _));
        }

        [TestMethod]
        public void MovementEvent_OfEachKind_ComesBackAsItWasWritten()
        {
            var walking = new InterpretedMotionState
            {
                CurrentStyle = MotionStance.SwordCombat,
                ForwardCommand = MotionCommand.RunForward,
                ForwardSpeed = 1.75f,
                TurnCommand = MotionCommand.TurnLeft,
                TurnSpeed = 1.5f,
                Commands = new[] { new MotionItem(MotionCommand.Wave, 0x7FFF, true, 1f) },
            };

            var kinds = new[]
            {
                new MovementData { Type = MovementType.Invalid, CurrentStyle = MotionStance.NonCombat },
                new MovementData { Type = MovementType.Invalid, CurrentStyle = MotionStance.SwordCombat, State = walking },
                new MovementData { Type = MovementType.Invalid, StandingLongJump = true, CurrentStyle = MotionStance.NonCombat, State = walking, StickyObjectId = 0x50000009 },
                new MovementData
                {
                    Type = MovementType.MoveToObject, CurrentStyle = MotionStance.NonCombat, TargetId = 0x50000002, TargetCell = Place.Cell, TargetOrigin = Place.Frame.Origin,
                    Parameters = MovementParams.CanWalk | MovementParams.CanRun, DistanceToObject = 0.6f, MinDistance = 0.1f, FailDistance = 100f, Speed = 1.2f, WalkRunThreshold = 15f,
                    DesiredHeading = 90f, RunRate = 2.1f,
                },
                new MovementData
                {
                    Type = MovementType.MoveToPosition, CurrentStyle = MotionStance.NonCombat, TargetCell = Place.Cell, TargetOrigin = Place.Frame.Origin,
                    Parameters = MovementParams.CanWalk, DistanceToObject = 0.6f, MinDistance = 0.1f, FailDistance = 100f, Speed = 1.2f, WalkRunThreshold = 15f, DesiredHeading = 90f, RunRate = 2.1f,
                },
                new MovementData { Type = MovementType.TurnToObject, CurrentStyle = MotionStance.NonCombat, TargetId = 0x50000002, TargetHeading = 45f, Parameters = MovementParams.CanWalk, Speed = 1f, DesiredHeading = 45f },
                new MovementData { Type = MovementType.TurnToHeading, CurrentStyle = MotionStance.NonCombat, Parameters = MovementParams.CanWalk, Speed = 1f, DesiredHeading = 270f },
            };

            var sizes = new[] { 4 + 4, 4 + 4 + 8 + 8 + 8, 4 + 4 + 8 + 8 + 8 + 4, 4 + 4 + 16 + 28 + 4, 4 + 16 + 28 + 4, 4 + 4 + 4 + 12, 4 + 12 };

            for (var i = 0; i < kinds.Length; i++)
            {
                var message = new GameMessageMovementEvent(0x50000001, 1, 2, 3, IsAutonomous: i % 2 == 0, kinds[i]);
                var written = WriteFields(message);

                Assert.HasCount(12 + sizes[i], written, kinds[i].Type.ToString());

                var reader = new MessageReader(written);

                Assert.IsTrue(GameMessageMovementEvent.TryRead(ref reader, out var back), kinds[i].Type.ToString());
                Assert.AreEqual(0, reader.Remaining);
                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(WriteFields(back)));
                Assert.AreEqual(message.IsAutonomous, back.IsAutonomous);
                Assert.AreEqual(kinds[i] with { State = default }, back.Movement with { State = default });
                Assert.AreEqual(kinds[i].State with { Commands = null }, back.Movement.State with { Commands = null });
            }

            // The third is stuck to an object and gathering itself: both flags, in the byte after the kind
            Assert.AreEqual(3, WriteFields(new GameMessageMovementEvent(0x50000001, 1, 2, 3, false, kinds[2]))[13]);

            // A kind of movement that is none of the five
            var unknown = WriteFields(new GameMessageMovementEvent(0x50000001, 1, 2, 3, false, kinds[0]));

            unknown[12] = 3;

            var refused = new MessageReader(unknown);

            Assert.IsFalse(GameMessageMovementEvent.TryRead(ref refused, out _));
        }

        [TestMethod]
        public void AMotionState_TakesAtMost31Actions()
        {
            var state = new InterpretedMotionState { Commands = new MotionItem[32] };

            Assert.ThrowsExactly<ArgumentException>(() =>
            {
                var writer = new MessageWriter(new byte[512]);

                state.Write(ref writer);
            });
        }

        private static byte[] WriteFields<T>(T message) where T : IMessageBody<T>
        {
            var writer = new MessageWriter(new byte[256]);

            message.Write(ref writer);

            return writer.WrittenSpan.ToArray();
        }

        private static GameMessageUpdatePosition Read(byte[] fields)
        {
            var reader = new MessageReader(fields);

            Assert.IsTrue(GameMessageUpdatePosition.TryRead(ref reader, out var message));
            Assert.AreEqual(0, reader.Remaining);

            return message;
        }
    }
}
