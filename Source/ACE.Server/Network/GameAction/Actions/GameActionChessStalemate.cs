using System;

using ChessStalemateMessage = ACE.Networking.Common.Messages.GameActions.GameActionChessStalemate;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Offer or confirm stalemate
    /// </summary>
    public static class GameActionChessStalemate
    {
        [GameAction(GameActionType.ChessStalemate)]
        public static void Handle(Session session, in ChessStalemateMessage message)
        {
            var stalemate = message.Offered;
            session.Player.HandleActionChessStalemate(stalemate);
        }
    }
}
