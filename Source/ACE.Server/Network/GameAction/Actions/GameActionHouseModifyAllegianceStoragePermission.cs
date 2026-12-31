using System;

using ModifyAllegianceStoragePermissionMessage = ACE.Networking.Common.Messages.GameActions.GameActionModifyAllegianceStoragePermission;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Modify whether allegiance members can access storage, /house storage add_allegiance / remove_allegiance
    /// </summary>
    public static class GameActionHouseModifyAllegianceStoragePermission
    {
        [GameAction(GameActionType.ModifyAllegianceStoragePermission)]
        public static void Handle(Session session, in ModifyAllegianceStoragePermissionMessage message)
        {
            //Console.WriteLine("Received 0x268 - House - ModifyAllegianceStoragePermission");

            // whether we are adding or removing permissions
            var add = message.Add;

            session.Player.HandleActionModifyAllegianceStoragePermission(add);
        }
    }
}
