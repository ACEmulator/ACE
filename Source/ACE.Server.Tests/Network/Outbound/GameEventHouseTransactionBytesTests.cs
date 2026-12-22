using System;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventHouseTransactionBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.HouseTransaction, Writer =>
                {
                    //Console.WriteLine("Sending 0x259 - GameEventHouseTransaction");
                    var noticeType = 2u;    // type of message to display
                    Writer.Write(noticeType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                return new GameEventHouseTransaction(session);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
