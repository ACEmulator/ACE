using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePublicUpdateVitalBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyAttribute2nd attribute = (PropertyAttribute2nd)4;
                uint ranks = 0x80001002u;
                uint baseValue = 0x80001003u;
                uint totalInvestment = 0x80001004u;
                uint currentValue = 0x80001005u;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PublicUpdateVital, Writer =>
                {
                    Writer.Write(worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateAttribute2ndLevel, attribute));
                    Writer.WriteGuid(worldObject.Guid);
                    Writer.Write((uint)attribute);
                    Writer.Write(ranks);
                    Writer.Write(baseValue);
                    Writer.Write(totalInvestment);
                    Writer.Write(currentValue);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyAttribute2nd attribute = (PropertyAttribute2nd)4;
                uint ranks = 0x80001002u;
                uint baseValue = 0x80001003u;
                uint totalInvestment = 0x80001004u;
                uint currentValue = 0x80001005u;
                return new GameMessagePublicUpdateVital(worldObject, attribute, ranks, baseValue, totalInvestment, currentValue);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
