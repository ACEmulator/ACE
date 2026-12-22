using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventConfirmationDoneBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ConfirmationType confirmationType = (ConfirmationType)4;
                uint contextId = 0x80001002u;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.CharacterConfirmationDone, Writer =>
                {
                    Writer.Write((uint)confirmationType);
                    Writer.Write(contextId);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ConfirmationType confirmationType = (ConfirmationType)4;
                uint contextId = 0x80001002u;
                return new GameEventConfirmationDone(session, confirmationType, contextId);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
