
namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageBootAccountBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                string Reason = null;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.AccountBoot, Writer =>
                {
                    if (Reason != null)
                    Writer.WriteString16L(Reason);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                string Reason = null;
                return new GameMessageBootAccount(Reason);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }

        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_1()
        {
            byte[] Expected()
            {
                string Reason = "Text \u00FC";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.AccountBoot, Writer =>
                {
                    if (Reason != null)
                    Writer.WriteString16L(Reason);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                string Reason = "Text \u00FC";
                return new GameMessageBootAccount(Reason);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
