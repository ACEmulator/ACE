using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePrivateUpdateVitalBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                CreatureVital creatureVital = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewVital(0x80003001u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PrivateUpdateVital, Writer =>
                {
                    Writer.Write(worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateAttribute2ndLevel, creatureVital.Vital));
                    Writer.Write((uint)creatureVital.Vital);
                    Writer.Write(creatureVital.Ranks);
                    Writer.Write(creatureVital.StartingValue);
                    Writer.Write(creatureVital.ExperienceSpent);
                    Writer.Write(creatureVital.Current);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                CreatureVital creatureVital = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewVital(0x80003001u);
                return new GameMessagePrivateUpdateVital(worldObject, creatureVital);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
