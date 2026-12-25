using System;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class PlayerMotionTests
    {
        [TestMethod]
        public void RunningObserverMatchesRetailWithoutChangingSelfEcho()
        {
            // UniquePortalGems frame 140016. Only identity and sequences require a world object.
            var expected = Convert.FromHexString("4cf700009e110050ba042910ec00010000003d0006000000070061242e400000");
            var subject = new Door(new Biota { Id = 0x5000119e });
            subject.Sequences.SetSequence(SequenceType.ObjectInstance, new UShortSequence(1210));
            subject.Sequences.SetSequence(SequenceType.ObjectMovement, new UShortSequence(4136));
            subject.Sequences.SetSequence(SequenceType.ObjectServerControl, new UShortSequence(236));
            var run = new Motion(MotionStance.NonCombat, MotionCommand.RunForward, BitConverter.ToSingle(expected, 26));
            var data = new MovementData(subject, run) { IsAutonomous = true };
            var echo = new GameMessageUpdateMotion(subject, data);
            var before = echo.Data.ToArray();

            var observer = echo.ForPlayerObserver(data, MotionStance.NonCombat);
            CollectionAssert.AreEqual(expected, observer.Data.ToArray());
            CollectionAssert.AreEqual(before, echo.Data.ToArray());
            Assert.AreEqual(7u, (uint)data.Invalid.State.Flags);
            Assert.AreEqual((ushort)4137, BitConverter.ToUInt16(subject.Sequences.GetCurrentSequence(SequenceType.ObjectMovement)));
        }

        [TestMethod]
        [DataRow(MotionStance.NonCombat, 0u)]
        [DataRow(MotionStance.HandCombat, 1u)]
        public void OmittedStanceUsesCurrentStyle(MotionStance stance, uint flags)
        {
            var subject = new Door(new Biota { Id = 0x5000119e });
            var data = new MovementData(subject) { IsAutonomous = true };
            data.Invalid = new MovementInvalid(data);
            var echo = new GameMessageUpdateMotion(subject, data);
            var bytes = echo.ForPlayerObserver(data, stance).Data.ToArray();
            Assert.AreEqual(unchecked((ushort)stance), BitConverter.ToUInt16(bytes, 18));
            Assert.AreEqual(flags, BitConverter.ToUInt32(bytes, 20));
        }

        [TestMethod]
        public void OnlyOrdinaryAutonomousMovementIsDeferred()
        {
            var data = new MovementData { CurrentStyle = MotionStance.HandCombat };
            data.Invalid = new MovementInvalid(data);
            Assert.IsFalse(GameMessageUpdateMotion.IsPlayerLocomotion(data));
            data.IsAutonomous = true;
            Assert.IsTrue(GameMessageUpdateMotion.IsPlayerLocomotion(data));
            data.MotionFlags = MotionFlags.StandingLongJump;
            Assert.IsFalse(GameMessageUpdateMotion.IsPlayerLocomotion(data));
            data.MotionFlags = MotionFlags.None;
            data.Invalid.State.ForwardCommand = MotionCommand.Wave;
            Assert.IsFalse(GameMessageUpdateMotion.IsPlayerLocomotion(data));
        }
    }
}
