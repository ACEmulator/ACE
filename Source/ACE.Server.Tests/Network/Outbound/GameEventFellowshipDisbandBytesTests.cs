
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventFellowshipDisbandBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.FellowshipDisband, Writer =>
                {
                    // empty base
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                return new GameEventFellowshipDisband(session);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
