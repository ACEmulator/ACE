
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventVictimNotificationBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string deathMessage = "Text \u00FCx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.VictimNotification, Writer =>
                {
                    // sent to player when they die
                    Writer.WriteString16L(deathMessage);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string deathMessage = "Text \u00FCx";
                return new GameEventVictimNotification(session, deathMessage);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
