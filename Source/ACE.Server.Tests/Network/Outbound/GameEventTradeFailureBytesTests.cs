using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventTradeFailureBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectGuid = 0x80001001u;
                WeenieError reason = (WeenieError)5;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.TradeFailure, Writer =>
                {
                    Writer.Write(objectGuid);
                    Writer.Write((uint)reason);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectGuid = 0x80001001u;
                WeenieError reason = (WeenieError)5;
                return new GameEventTradeFailure(session, objectGuid, reason);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
