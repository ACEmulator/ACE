using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageDeleteObjectBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.ObjectDelete, Writer =>
                {
                    Writer.WriteGuid(worldObject.Guid);
                    Writer.Write(worldObject.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
                    Writer.Align();
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                return new GameMessageDeleteObject(worldObject);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
