
namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageServerNameBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                string serverName = "Text \u00FC";
                int currentConnections = -10 - 1;
                int maxConnections = -10 - 2;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.ServerName, Writer =>
                {
                    Writer.Write(currentConnections);
                    Writer.Write(maxConnections);
                    Writer.WriteString16L(serverName);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                string serverName = "Text \u00FC";
                int currentConnections = -10 - 1;
                int maxConnections = -10 - 2;
                return new GameMessageServerName(serverName, currentConnections, maxConnections);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
