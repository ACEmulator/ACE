using ChessMovePassMessage = ACE.Networking.Common.Messages.GameActions.GameActionChessMovePass;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Skips a chess move
    /// </summary>
    public static class GameActionChessMovePass
    {
        [GameAction(GameActionType.ChessMovePass)]
        public static void Handle(Session session, in ChessMovePassMessage message)
        {
            session.Player.HandleActionChessMovePass();
        }
    }
}
