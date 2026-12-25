using ChessQuitMessage = ACE.Networking.Common.Messages.GameActions.GameActionChessQuit;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Quits a chess game
    /// </summary>
    public static class GameActionChessQuit
    {
        [GameAction(GameActionType.ChessQuit)]
        public static void Handle(Session session, in ChessQuitMessage message)
        {
            session.Player.HandleActionChessQuit();
        }
    }
}
