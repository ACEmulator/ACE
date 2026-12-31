using ACE.Server.Entity.Chess;

using ChessMoveMessage = ACE.Networking.Common.Messages.GameActions.GameActionChessMove;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Makes a chess move
    /// </summary>
    public static class GameActionChessMove
    {
        [GameAction(GameActionType.ChessMove)]
        public static void Handle(Session session, in ChessMoveMessage message)
        {
            var from = new ChessPieceCoord(message.FromX, message.FromY);
            var to = new ChessPieceCoord(message.ToX, message.ToY);

            session.Player.HandleActionChessMove(from, to);
        }
    }
}
