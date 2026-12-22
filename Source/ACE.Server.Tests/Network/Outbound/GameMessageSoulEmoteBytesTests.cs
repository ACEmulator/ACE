
namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageSoulEmoteBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                uint senderId = 0x80001000u;
                string senderName = "Text \u00FCx";
                string emoteText = "Text \u00FCxx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.SoulEmote, Writer =>
                {
                    Writer.Write(senderId);
                    Writer.WriteString16L(senderName);
                    Writer.WriteString16L(emoteText);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                uint senderId = 0x80001000u;
                string senderName = "Text \u00FCx";
                string emoteText = "Text \u00FCxx";
                return new GameMessageSoulEmote(senderId, senderName, emoteText);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
