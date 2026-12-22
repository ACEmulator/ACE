
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventEvasionDefenderNotificationBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string attackerName = "Text \u00FCx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.EvasionDefenderNotification, Writer =>
                {
                    Writer.WriteString16L(attackerName);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string attackerName = "Text \u00FCx";
                return new GameEventEvasionDefenderNotification(session, attackerName);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
