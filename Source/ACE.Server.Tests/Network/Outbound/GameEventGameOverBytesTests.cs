using ACE.Entity;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventGameOverBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid boardGuid = new ObjectGuid(0x50000001u);
                int teamWinner = -10 - 2;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.GameOver, Writer =>
                {
                    Writer.Write(boardGuid.Full);
                    Writer.Write(teamWinner);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid boardGuid = new ObjectGuid(0x50000001u);
                int teamWinner = -10 - 2;
                return new GameEventGameOver(session, boardGuid, teamWinner);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
