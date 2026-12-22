
using ACE.Entity.Enum;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventCloseGroundContainerBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                Container container = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<Container>(0x80002001u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.CloseGroundContainer, Writer =>
                {
                    Writer.Write(container.Guid.Full);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                Container container = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<Container>(0x80002001u);
                return new GameEventCloseGroundContainer(session, container);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
