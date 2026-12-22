using System;

using RemoveAllStoragePermissionMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveAllStoragePermission;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Removes all storage permissions, /house storage remove_all
    /// </summary>
    public static class GameActionHouseRemoveAllStoragePermission
    {
        [GameAction(GameActionType.RemoveAllStoragePermission)]
        public static void Handle(Session session, in RemoveAllStoragePermissionMessage message)
        {
            //Console.WriteLine("Received 0x24C - House - RemoveAllStoragePermission");
            session.Player.HandleActionRemoveAllStorage();
        }
    }
}
