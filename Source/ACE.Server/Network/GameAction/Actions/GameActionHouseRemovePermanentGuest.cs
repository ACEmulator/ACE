using System;

using ACE.Common.Extensions;

using RemovePermanentGuestMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemovePermanentGuest;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Removes a specific player from your house guest list, /house guest remove
    /// </summary>
    public static class GameActionHouseRemovePermanentGuest
    {
        [GameAction(GameActionType.RemovePermanentGuest)]
        public static void Handle(Session session, in RemovePermanentGuestMessage message)
        {
            //Console.WriteLine("Received 0x246 - HouseRemovePermanentGuest");

            var guestName = message.GuestName;

            session.Player.HandleActionRemoveGuest(guestName);
        }
    }
}
