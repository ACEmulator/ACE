using QueryMotdMessage = ACE.Networking.Common.Messages.GameActions.GameActionQueryMotd;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionQueryMotd
    {
        [GameAction(GameActionType.QueryMotd)]
        public static void Handle(Session session, in QueryMotdMessage message)
        {
            session.Player.HandleActionQueryMotd();
        }
    }
}
