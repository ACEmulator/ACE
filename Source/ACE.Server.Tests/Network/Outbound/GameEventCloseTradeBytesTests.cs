using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventCloseTradeBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                EndTradeReason endTradeReason = (EndTradeReason)4;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.CloseTrade, Writer =>
                {
                    Writer.Write((uint)endTradeReason);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                EndTradeReason endTradeReason = (EndTradeReason)4;
                return new GameEventCloseTrade(session, endTradeReason);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
