using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePublicUpdatePropertyFloatBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyFloat property = (PropertyFloat)4;
                double value = 2.25 + 2;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PublicUpdatePropertyFloat, Writer =>
                {
                    Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.UpdatePropertyDouble, property));
                    Writer.WriteGuid(worldObject.Guid);
                    Writer.Write((uint)property);
                    Writer.Write(value);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyFloat property = (PropertyFloat)4;
                double value = 2.25 + 2;
                return new GameMessagePublicUpdatePropertyFloat(worldObject, property, value);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
