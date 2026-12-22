using System;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventUpdateTitleBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint title = 0x80001001u;
                bool setAsDisplayTitle = true;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.UpdateTitle, Writer =>
                {
                    Writer.Write(title);
                    Writer.Write(Convert.ToUInt32(setAsDisplayTitle));
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint title = 0x80001001u;
                bool setAsDisplayTitle = true;
                return new GameEventUpdateTitle(session, title, setAsDisplayTitle);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
