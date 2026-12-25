using ACE.Common.Extensions;

using AddPlayerPermissionMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddPlayerPermission;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAddPlayerPermission
    {
        [GameAction(GameActionType.AddPlayerPermission)]
        public static void Handle(Session session, in AddPlayerPermissionMessage message)
        {
            // player to grant corpse looting permissions to
            var playerName = message.PlayerName;

            session.Player.HandleActionAddPlayerPermission(playerName);
        }
    }
}
