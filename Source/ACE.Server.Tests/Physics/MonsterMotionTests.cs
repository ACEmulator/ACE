using System;
using System.Runtime.CompilerServices;

using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Network.Structure;
using ACE.Server.Physics;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class MonsterMotionTests
    {
        // Only the motion serializer and physics coordinates are needed. Full
        // creature initialization requires a loaded world and character DAT.
        private sealed class Subject : Creature
        {
            private Subject() : base(new Biota()) { }

            public static Subject Create()
            {
                var subject = (Subject)RuntimeHelpers.GetUninitializedObject(typeof(Subject));
                subject.IsMonster = true;
                subject.PhysicsObj = new PhysicsObj();
                subject.CurrentMotionState = new Motion(MotionStance.NonCombat, MotionCommand.Ready);
                return subject;
            }
        }

        [TestMethod]
        public void RavenHunterNeutralBody()
        {
            var subject = Subject.Create();
            var idle = new Motion(MotionStance.NonCombat, MotionCommand.Invalid);
            var data = new MovementData(subject, idle).Serialize();
            CollectionAssert.AreEqual(Convert.FromHexString("00003D0000000000"), data);
        }

        [TestMethod]
        [DataRow(MotionCommand.Ready)]
        [DataRow(MotionCommand.Wave)]
        public void ExplicitCommandsKeepTheirFlags(MotionCommand command)
        {
            var motion = new Motion(MotionStance.NonCombat, command);
            var data = new MovementData(Subject.Create(), motion).Serialize();
            Assert.AreEqual(3u, BitConverter.ToUInt32(data, 4));
        }

        [TestMethod]
        public void TurnToObjectKeepsTheTwoHeadingsSeparate()
        {
            var subject = Subject.Create();
            var motion = new Motion(MotionStance.HandCombat)
            {
                MovementType = MovementType.TurnToObject,
                DesiredHeading = 236.18759f
            };
            motion.MoveToParameters.DesiredHeading = 0;
            var data = new MovementData(subject, motion).Serialize();
            Assert.AreEqual(motion.DesiredHeading, BitConverter.ToSingle(data, 8));
            Assert.AreEqual(0f, BitConverter.ToSingle(data, 20));
        }
    }
}
