using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventConfirmationRequestBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ConfirmationType confirmationType = (ConfirmationType)4;
                uint context = 0x80001002u;
                string text = "Text \u00FCxxx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.CharacterConfirmationRequest, Writer =>
                {
                    Writer.Write((uint)confirmationType);
                    Writer.Write(context);
                    Writer.WriteString16L(text);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ConfirmationType confirmationType = (ConfirmationType)4;
                uint context = 0x80001002u;
                string text = "Text \u00FCxxx";
                return new GameEventConfirmationRequest(session, confirmationType, context, text);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
