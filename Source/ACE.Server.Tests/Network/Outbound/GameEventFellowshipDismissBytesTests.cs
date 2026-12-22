using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventFellowshipDismissBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                Player dismissedPlayer = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewPlayer(0x50002001u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.FellowshipDismiss, Writer =>
                {
                    // can be both S2C and C2S?
                    Writer.Write(dismissedPlayer.Guid.Full);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                Player dismissedPlayer = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewPlayer(0x50002001u);
                return new GameEventFellowshipDismiss(session, dismissedPlayer);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
