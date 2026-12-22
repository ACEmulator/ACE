using ACE.Entity;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventDeclineTradeBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid whoDeclined = new ObjectGuid(0x50000001u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.DeclineTrade, Writer =>
                {
                    Writer.WriteGuid(whoDeclined);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid whoDeclined = new ObjectGuid(0x50000001u);
                return new GameEventDeclineTrade(session, whoDeclined);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
