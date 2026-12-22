using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventChannelBroadcastBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                Channel chatChannel = (Channel)4;
                string senderName = "Text \u00FCxx";
                string messageText = "Text \u00FCxxx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.ChannelBroadcast, Writer =>
                {
                    Writer.Write((uint)chatChannel);
                    Writer.WriteString16L(senderName); // This should be "" when sending back to initiator which makes client go "You Say..." instead of "PlayerName says..."
                    Writer.WriteString16L(messageText);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                Channel chatChannel = (Channel)4;
                string senderName = "Text \u00FCxx";
                string messageText = "Text \u00FCxxx";
                return new GameEventChannelBroadcast(session, chatChannel, senderName, messageText);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
