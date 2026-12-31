using TeleToLifestoneMessage = ACE.Networking.Common.Messages.GameActions.GameActionTeleToLifestone;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionTeleToLifestone
    {
        [GameAction(GameActionType.TeleToLifestone)]
        public static void Handle(Session session, in TeleToLifestoneMessage message)
        {
            session.Player.HandleActionTeleToLifestone();
        }
    }
}
