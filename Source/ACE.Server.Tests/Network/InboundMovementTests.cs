using System;
using System.IO;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameActions;
using ACE.Server.Entity;
using ACE.Server.Network.Structure;

using ReceivedMotionItem = ACE.Networking.Common.Messages.Structures.MotionItem;
using ReceivedRawMotionState = ACE.Networking.Common.Messages.Structures.RawMotionState;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// The movement handlers take the library's definitions. What they make of one is what the server's own readers made of the same bytes.
    /// </summary>
    [TestClass]
    public class InboundMovementTests
    {
        private static readonly MotionCommand[] commands =
        {
            MotionCommand.Wave,                 // a soul emote: kept
            MotionCommand.BowDeep,              // a soul emote: kept
            MotionCommand.WalkForward,          // no soul emote: left out
            (MotionCommand)0xFFFE,              // not a command at all
        };

        [TestMethod]
        public void AMoveToStateFromTheDefinitionIsTheOneReadFromTheBytes()
        {
            var random = new Random(1);

            for (var i = 0; i < 5000; i++)
            {
                var items = new ReceivedMotionItem[random.Next(4) == 0 ? random.Next(1, 4) : 0];

                for (var j = 0; j < items.Length; j++)
                    items[j] = new ReceivedMotionItem(commands[random.Next(commands.Length)], (ushort)random.Next(0x8000), random.Next(2) == 0, random.Next(3) == 0 ? 1.5f : 1.0f);

                var state = new ReceivedRawMotionState
                {
                    CurrentHoldKey = random.Next(2) == 0 ? (HoldKey)random.Next(3) : null,
                    CurrentStyle = random.Next(2) == 0 ? MotionStance.SwordCombat : null,
                    ForwardCommand = random.Next(2) == 0 ? MotionCommand.WalkForward : null,
                    ForwardHoldKey = random.Next(2) == 0 ? (HoldKey)random.Next(3) : null,
                    ForwardSpeed = random.Next(2) == 0 ? random.NextSingle() * 3 - 1 : null,
                    SidestepCommand = random.Next(2) == 0 ? MotionCommand.SideStepRight : null,
                    SidestepHoldKey = random.Next(2) == 0 ? (HoldKey)random.Next(3) : null,
                    SidestepSpeed = random.Next(2) == 0 ? random.NextSingle() * 3 - 1 : null,
                    TurnCommand = random.Next(2) == 0 ? MotionCommand.TurnRight : null,
                    TurnHoldKey = random.Next(2) == 0 ? (HoldKey)random.Next(3) : null,
                    TurnSpeed = random.Next(2) == 0 ? random.NextSingle() * 3 - 1 : null,
                    Commands = items,
                };

                var message = new GameActionMoveToState(state, RandomPosition(random), (ushort)random.Next(0x10000), (ushort)random.Next(0x10000), (ushort)random.Next(0x10000), (ushort)random.Next(0x10000), random.Next(2) == 0, random.Next(2) == 0);

                var writer = new MessageWriter(new byte[512]);
                message.Write(ref writer);
                var bytes = writer.WrittenSpan.ToArray();

                var before = new MoveToState(null, new BinaryReader(new MemoryStream(bytes)));

                var reader = new MessageReader(bytes);
                Assert.IsTrue(GameActionMoveToState.TryRead(ref reader, out var read));

                var now = new MoveToState(null, in read);

                Same(before.Position, now.Position);

                Assert.AreEqual(before.InstanceSequence, now.InstanceSequence);
                Assert.AreEqual(before.ServerControlSequence, now.ServerControlSequence);
                Assert.AreEqual(before.TeleportSequence, now.TeleportSequence);
                Assert.AreEqual(before.ForcePositionSequence, now.ForcePositionSequence);
                Assert.AreEqual(before.ContactLongJump, now.ContactLongJump);
                Assert.AreEqual(before.Contact, now.Contact);
                Assert.AreEqual(before.StandingLongJump, now.StandingLongJump);

                var a = before.RawMotionState;
                var b = now.RawMotionState;

                Assert.AreSame(now, b.MoveToState);
                Assert.AreEqual(a.PackedFlags, b.PackedFlags);
                Assert.AreEqual(a.Flags, b.Flags);
                Assert.AreEqual(a.CommandListLength, b.CommandListLength);
                Assert.AreEqual(a.CurrentHoldKey, b.CurrentHoldKey);
                Assert.AreEqual(a.CurrentStyle, b.CurrentStyle);
                Assert.AreEqual(a.ForwardCommand, b.ForwardCommand);
                Assert.AreEqual(a.ForwardHoldKey, b.ForwardHoldKey);
                Assert.AreEqual(a.ForwardSpeed, b.ForwardSpeed);
                Assert.AreEqual(a.SidestepCommand, b.SidestepCommand);
                Assert.AreEqual(a.SidestepHoldKey, b.SidestepHoldKey);
                Assert.AreEqual(a.SidestepSpeed, b.SidestepSpeed);
                Assert.AreEqual(a.TurnCommand, b.TurnCommand);
                Assert.AreEqual(a.TurnHoldKey, b.TurnHoldKey);
                Assert.AreEqual(a.TurnSpeed, b.TurnSpeed);

                Assert.AreEqual(a.Commands == null, b.Commands == null);

                if (a.Commands == null)
                    continue;

                Assert.AreEqual(a.Commands.Count, b.Commands.Count);

                for (var j = 0; j < a.Commands.Count; j++)
                {
                    Assert.AreEqual(a.Commands[j].MotionCommand, b.Commands[j].MotionCommand);
                    Assert.AreEqual(a.Commands[j].PackedSequence, b.Commands[j].PackedSequence);
                    Assert.AreEqual(a.Commands[j].ServerActionSequence, b.Commands[j].ServerActionSequence);
                    Assert.AreEqual(a.Commands[j].IsAutonomous, b.Commands[j].IsAutonomous);
                    Assert.AreEqual(a.Commands[j].Speed, b.Commands[j].Speed);
                }
            }
        }

        [TestMethod]
        public void AReceivedPositionIsTheOneReadFromTheBytes()
        {
            var random = new Random(2);

            for (var i = 0; i < 5000; i++)
            {
                var position = RandomPosition(random);

                var writer = new MessageWriter(new byte[64]);
                writer.WritePosition(position);

                Same(new Position(new BinaryReader(new MemoryStream(writer.WrittenSpan.ToArray()))), position.ReceivedPosition());
            }
        }

        private static WorldPosition RandomPosition(Random random)
        {
            // a cell of 0 inside a landblock too: the server's reader left it as it came
            var cell = (uint)random.Next(0x10000) << 16 | (random.Next(8) == 0 ? 0u : (uint)random.Next(1, 0x200));

            var origin = new Vector3(random.NextSingle() * 400 - 100, random.NextSingle() * 400 - 100, random.NextSingle() * 200);
            var orientation = new Quaternion(random.NextSingle(), random.NextSingle(), random.NextSingle(), random.NextSingle());

            return new WorldPosition(cell, origin, orientation);
        }

        private static void Same(Position before, Position now)
        {
            Assert.AreEqual(before.LandblockId.Raw, now.LandblockId.Raw);
            Assert.AreEqual(before.Cell, now.Cell);
            Assert.AreEqual(before.PositionX, now.PositionX);
            Assert.AreEqual(before.PositionY, now.PositionY);
            Assert.AreEqual(before.PositionZ, now.PositionZ);
            Assert.AreEqual(before.RotationW, now.RotationW);
            Assert.AreEqual(before.RotationX, now.RotationX);
            Assert.AreEqual(before.RotationY, now.RotationY);
            Assert.AreEqual(before.RotationZ, now.RotationZ);
        }
    }
}
