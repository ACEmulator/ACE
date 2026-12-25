using System.Net;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Network;
using ACE.Server.Network.Enum;
using ACE.Server.Network.Managers;

namespace ACE.Server.Tests.Network
{
    [TestClass]
    public class InboundMessageManagerTests
    {
        /// <summary>
        /// Initialize throws for a handler whose attribute and whose message definition name two kinds of message, and for two handlers of one kind.
        /// </summary>
        [TestMethod]
        public void EveryHandlerRegisters()
        {
            InboundMessageManager.Initialize();
        }

        [TestMethod]
        public void AMessageThatNoHandlerTakesIsDropped()
        {
            InboundMessageManager.Initialize();

            var session = new Session(new IPEndPoint(IPAddress.Loopback, 9000)) { State = SessionState.WorldConnected };

            // too short for a header; no such message; a game action too short for its header; no such action; a Talk without its text
            InboundMessageManager.HandleClientMessage(session, new byte[] { 0xB1, 0xF7 });
            InboundMessageManager.HandleClientMessage(session, new byte[] { 0xEE, 0xEE, 0x00, 0x00 });
            InboundMessageManager.HandleClientMessage(session, new byte[] { 0xB1, 0xF7, 0x00, 0x00, 1, 0, 0, 0 });
            InboundMessageManager.HandleClientMessage(session, new byte[] { 0xB1, 0xF7, 0x00, 0x00, 1, 0, 0, 0, 0xEE, 0xEE, 0x00, 0x00 });
            InboundMessageManager.HandleClientMessage(session, new byte[] { 0xB1, 0xF7, 0x00, 0x00, 1, 0, 0, 0, 0x15, 0x00, 0x00, 0x00 });
        }
    }
}
