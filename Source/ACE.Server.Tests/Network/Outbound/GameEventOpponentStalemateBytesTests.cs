using System;
using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventOpponentStalemateBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid boardGuid = new ObjectGuid(0x50000001u);
                ChessColor color = (ChessColor)5;
                bool stalemate = false;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.OpponentStalemate, Writer =>
                {
                    Writer.Write(boardGuid.Full);
                    Writer.Write((int)color);
                    Writer.Write(Convert.ToInt32(stalemate));  // 1 = offering stalemate, 0 = retracting stalemate
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ObjectGuid boardGuid = new ObjectGuid(0x50000001u);
                ChessColor color = (ChessColor)5;
                bool stalemate = false;
                return new GameEventOpponentStalemate(session, boardGuid, color, stalemate);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
