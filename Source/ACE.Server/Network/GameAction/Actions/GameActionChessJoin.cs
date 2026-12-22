using ChessJoinMessage = ACE.Networking.Common.Messages.GameActions.GameActionChessJoin;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Joins a chess game
    /// </summary>
    public static class GameActionChessJoin
    {
        [GameAction(GameActionType.ChessJoin)]
        public static void Handle(Session session, in ChessJoinMessage message)
        {
            var boardGuid = message.BoardId;   // chessboard guid
            var color = message.Team;        // expecting -1 here, unused?

            session.Player.HandleActionChessJoin(boardGuid);
        }
    }
}
