using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventAddToTradeBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectGuid = 0x80001001u;
                TradeSide tradeSide = (TradeSide)5;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.AddToTrade, Writer =>
                {
                    Writer.Write(objectGuid);
                    Writer.Write((uint)tradeSide);
                    Writer.Write(0);    // location / slot
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectGuid = 0x80001001u;
                TradeSide tradeSide = (TradeSide)5;
                return new GameEventAddToTrade(session, objectGuid, tradeSide);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
