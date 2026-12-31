using System;

using AddAllStoragePermissionMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddAllStoragePermission;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Adds all to your storage permissions, /house storage add -all
    /// </summary>
    public static class GameActionHouseAddAllStoragePermission
    {
        [GameAction(GameActionType.AddAllStoragePermission)]
        public static void Handle(Session session, in AddAllStoragePermissionMessage message)
        {
            //Console.WriteLine("Received 0x25C - House - AddAllStoragePermission");

            session.Player.HandleActionAllStorage();
        }
    }
}
