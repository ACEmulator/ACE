using ACE.Common.Extensions;

using RemovePlayerPermissionMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemovePlayerPermission;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemovePlayerPermission
    {
        [GameAction(GameActionType.RemovePlayerPermission)]
        public static void Handle(Session session, in RemovePlayerPermissionMessage message)
        {
            // player to revoke corpse looting permissions from
            var playerName = message.PlayerName;

            session.Player.HandleActionRemovePlayerPermission(playerName);
        }
    }
}
