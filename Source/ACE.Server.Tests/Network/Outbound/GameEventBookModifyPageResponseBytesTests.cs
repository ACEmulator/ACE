using System;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventBookModifyPageResponseBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint bookGuid = 0x80001001u;
                int page = -10 - 2;
                bool success = false;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.BookModifyPageResponse, Writer =>
                {
                    Writer.Write(bookGuid);
                    Writer.Write(page);     // 0-based
                    Writer.Write(Convert.ToUInt32(success));
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint bookGuid = 0x80001001u;
                int page = -10 - 2;
                bool success = false;
                return new GameEventBookModifyPageResponse(session, bookGuid, page, success);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
