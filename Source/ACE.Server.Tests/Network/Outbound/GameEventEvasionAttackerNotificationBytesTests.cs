
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventEvasionAttackerNotificationBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string defenderName = "Text \u00FCx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.EvasionAttackerNotification, Writer =>
                {
                    Writer.WriteString16L(defenderName);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string defenderName = "Text \u00FCx";
                return new GameEventEvasionAttackerNotification(session, defenderName);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
