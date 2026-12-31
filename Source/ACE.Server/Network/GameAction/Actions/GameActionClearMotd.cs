using ClearMotdMessage = ACE.Networking.Common.Messages.GameActions.GameActionClearMotd;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionClearMotd
    {
        [GameAction(GameActionType.ClearMotd)]
        public static void Handle(Session session, in ClearMotdMessage message)
        {
            session.Player.HandleActionClearMotd();
        }
    }
}
