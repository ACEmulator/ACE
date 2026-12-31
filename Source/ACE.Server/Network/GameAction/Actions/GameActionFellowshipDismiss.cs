using FellowshipDismissMessage = ACE.Networking.Common.Messages.GameActions.GameActionFellowshipDismiss;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionFellowshipDismiss
    {
        [GameAction(GameActionType.FellowshipDismiss)]
        public static void Handle(Session session, in FellowshipDismissMessage message)
        {
            uint playerIdToDismiss = message.PlayerId;

            if (session.Player.Fellowship != null)
                session.Player.FellowshipDismissPlayer(playerIdToDismiss);
        }
    }
}
