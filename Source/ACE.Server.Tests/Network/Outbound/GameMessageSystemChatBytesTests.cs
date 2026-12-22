using ACE.Entity.Enum;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageSystemChatBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                string message = "Text \u00FC";
                ChatMessageType chatMessageType = (ChatMessageType)4;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.ServerMessage, Writer =>
                {
                    Writer.WriteString16L(message);
                    Writer.Write((int)chatMessageType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                string message = "Text \u00FC";
                ChatMessageType chatMessageType = (ChatMessageType)4;
                return new GameMessageSystemChat(message, chatMessageType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
