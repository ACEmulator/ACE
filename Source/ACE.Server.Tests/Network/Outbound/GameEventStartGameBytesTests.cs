using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventStartGameBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid boardGuid = new ObjectGuid(0x50000001u);
                ChessColor color = (ChessColor)5;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.StartGame, Writer =>
                {
                    Writer.Write(boardGuid.Full);
                    Writer.Write((int)color);     // which team that should go first
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid boardGuid = new ObjectGuid(0x50000001u);
                ChessColor color = (ChessColor)5;
                return new GameEventStartGame(session, boardGuid, color);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
