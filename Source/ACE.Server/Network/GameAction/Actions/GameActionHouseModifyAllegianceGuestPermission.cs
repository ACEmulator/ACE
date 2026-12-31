using System;

using ModifyAllegianceGuestPermissionMessage = ACE.Networking.Common.Messages.GameActions.GameActionModifyAllegianceGuestPermission;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Modify whether allegiance members are guests, /house guest add_allegiance / remove_allegiance
    /// </summary>
    public static class GameActionHouseModifyAllegianceGuestPermission
    {
        [GameAction(GameActionType.ModifyAllegianceGuestPermission)]
        public static void Handle(Session session, in ModifyAllegianceGuestPermissionMessage message)
        {
            //Console.WriteLine("Received 0x267 - House - ModifyAllegianceGuestPermission");

            // whether we are adding or removing permissions
            var add = message.Add;

            session.Player.HandleActionModifyAllegianceGuestPermission(add);
        }
    }
}
