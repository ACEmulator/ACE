using ACE.Entity;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventRegisterTradeBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid initiator = new ObjectGuid(0x50000001u);
                ObjectGuid partner = new ObjectGuid(0x50000002u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.RegisterTrade, Writer =>
                {
                    Writer.WriteGuid(initiator);
                    Writer.WriteGuid(partner);
                    Writer.Write(0L);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid initiator = new ObjectGuid(0x50000001u);
                ObjectGuid partner = new ObjectGuid(0x50000002u);
                return new GameEventRegisterTrade(session, initiator, partner);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
