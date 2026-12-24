using System;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class DoorMotionTests
    {
        // Complete reassembled retail F74C messages. Seed only identity and sequence headers.
        [TestMethod]
        [DataRow("4cf7000026d09475010003000300000000003d00020000000b000000", MotionCommand.On)]
        [DataRow("4cf7000052501f70640028002800000000003d00020000000c000000", MotionCommand.Off)]
        [DataRow("4cf700000c202870150703000300000000003d00020000000b000000", MotionCommand.On)]
        public void DoorTransitionsMatchRetail(string hex, MotionCommand command)
        {
            var expected = Convert.FromHexString(hex);
            var door = new Door(new Biota { Id = BitConverter.ToUInt32(expected, 4) });
            door.Sequences.SetSequence(SequenceType.ObjectInstance, new UShortSequence(BitConverter.ToUInt16(expected, 8)));
            door.Sequences.SetSequence(SequenceType.ObjectMovement, new UShortSequence((ushort)(BitConverter.ToUInt16(expected, 10) - 1)));
            door.Sequences.SetSequence(SequenceType.ObjectServerControl, new UShortSequence((ushort)(BitConverter.ToUInt16(expected, 12) - 1)));

            var message = new GameMessageUpdateMotion(door, new Motion(MotionStance.NonCombat, command));
            CollectionAssert.AreEqual(expected, message.Data.ToArray());
        }

        [TestMethod]
        public void OtherDoorCommandsKeepTheInnerStance()
        {
            var door = new Door(new Biota { Id = 0x7594D026 });
            var message = new GameMessageUpdateMotion(door, new Motion(MotionStance.NonCombat, MotionCommand.Ready));
            Assert.AreEqual(3u, BitConverter.ToUInt32(message.Data.ToArray(), 20));
        }
    }
}
