using ACE.Entity.Enum;
using System;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventHouseStatusBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WeenieError weenieError = (WeenieError)4;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.HouseStatus, Writer =>
                {
                    //Console.WriteLine("Sending 0x226 - HouseStatus");
                    //var noticeType = 2u;    // type of message to display
                    Writer.Write((uint)weenieError);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WeenieError weenieError = (WeenieError)4;
                return new GameEventHouseStatus(session, weenieError);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
