using ACE.Entity.Enum;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageHearRangedSpeechBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                string messageText = "Text \u00FC";
                string senderName = "Text \u00FCx";
                uint senderID = 0x80001002u;
                float range = 1.5f + 3;
                ChatMessageType chatMessageType = (ChatMessageType)7;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.HearRangedSpeech, Writer =>
                {
                    Writer.WriteString16L(messageText);
                    Writer.WriteString16L(senderName);
                    Writer.Write(senderID);
                    Writer.Write(range);
                    Writer.Write((uint)chatMessageType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                string messageText = "Text \u00FC";
                string senderName = "Text \u00FCx";
                uint senderID = 0x80001002u;
                float range = 1.5f + 3;
                ChatMessageType chatMessageType = (ChatMessageType)7;
                return new GameMessageHearRangedSpeech(messageText, senderName, senderID, range, chatMessageType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
