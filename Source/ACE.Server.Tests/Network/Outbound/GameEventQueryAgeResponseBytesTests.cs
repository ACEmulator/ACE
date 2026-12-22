
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventQueryAgeResponseBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string targetName = "Text \u00FCx";
                string age = "Text \u00FCxx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.QueryAgeResponse, Writer =>
                {
                    Writer.WriteString16L(targetName);
                    Writer.WriteString16L(age);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string targetName = "Text \u00FCx";
                string age = "Text \u00FCxx";
                return new GameEventQueryAgeResponse(session, targetName, age);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
