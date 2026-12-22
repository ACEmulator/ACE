using System;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventHouseUpdateRentTimeBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.UpdateRentTime, Writer =>
                {
                    //Console.WriteLine("Sending 0x227 - House - UpdateRentTime");
                    var rentTime = 0u;  // when the current maintenance period began (unix timestamp)
                    Writer.Write(rentTime);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                return new GameEventHouseUpdateRentTime(session);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
