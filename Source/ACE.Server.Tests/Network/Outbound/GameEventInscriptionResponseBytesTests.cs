using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventInscriptionResponseBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002001u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.GetInscriptionResponse, Writer =>
                {
                    Writer.WriteGuid(worldObject.Guid);
                    Writer.WriteString16L(worldObject.Inscription);
                    Writer.WriteGuid(session.Player.Guid);
                    Writer.WriteString16L(worldObject.ScribeName);
                    Writer.WriteString16L(worldObject.ScribeAccount);
                    Writer.Align();
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002001u);
                return new GameEventInscriptionResponse(session, worldObject);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
