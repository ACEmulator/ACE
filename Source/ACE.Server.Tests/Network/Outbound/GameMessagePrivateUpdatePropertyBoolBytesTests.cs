using System;
using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePrivateUpdatePropertyBoolBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyBool property = (PropertyBool)4;
                bool value = true;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PrivateUpdatePropertyBool, Writer =>
                {
                    Writer.Write(worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdatePropertyBool, property));
                    Writer.Write((uint)property);
                    Writer.Write(Convert.ToUInt32(value));
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                PropertyBool property = (PropertyBool)4;
                bool value = true;
                return new GameMessagePrivateUpdatePropertyBool(worldObject, property, value);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
