using ACE.Entity.Enum;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageHearSpeechBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                string messageText = "Text \u00FC";
                string senderName = "Text \u00FCx";
                uint senderID = 0x80001002u;
                ChatMessageType chatMessageType = (ChatMessageType)6;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.HearSpeech, Writer =>
                {
                    Writer.WriteString16L(messageText);
                    Writer.WriteString16L(senderName);
                    Writer.Write(senderID);
                    Writer.Write((uint)chatMessageType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                string messageText = "Text \u00FC";
                string senderName = "Text \u00FCx";
                uint senderID = 0x80001002u;
                ChatMessageType chatMessageType = (ChatMessageType)6;
                return new GameMessageHearSpeech(messageText, senderName, senderID, chatMessageType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
