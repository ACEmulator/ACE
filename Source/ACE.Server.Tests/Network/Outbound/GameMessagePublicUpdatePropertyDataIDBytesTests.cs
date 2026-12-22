using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePublicUpdatePropertyDataIDBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyDataId property = (PropertyDataId)4;
                uint value = 0x80001002u;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PublicUpdatePropertyDataID, Writer =>
                {
                    Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.UpdatePropertyDataID, property));
                    Writer.WriteGuid(worldObject.Guid);
                    Writer.Write((uint)property);
                    Writer.Write(value);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyDataId property = (PropertyDataId)4;
                uint value = 0x80001002u;
                return new GameMessagePublicUpdatePropertyDataID(worldObject, property, value);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
