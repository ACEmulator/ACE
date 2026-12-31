using System;

using ACE.Common.Extensions;

using ChangeStoragePermissionMessage = ACE.Networking.Common.Messages.GameActions.GameActionChangeStoragePermission;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Changes a specific player's storage permission, /house storage add/remove
    /// </summary>
    public static class GameActionHouseChangeStoragePermission
    {
        [GameAction(GameActionType.ChangeStoragePermission)]
        public static void Handle(Session session, in ChangeStoragePermissionMessage message)
        {
            //Console.WriteLine("Received 0x249 - House - ChangeStoragePermissions");

            var guestName = message.GuestName;
            var hasPermission = message.Allowed;

            session.Player.HandleActionModifyStorage(guestName, hasPermission);
        }
    }
}
