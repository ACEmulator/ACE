using System;

using RemoveAllPermanentGuestsMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveAllPermanentGuests;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Removes all guests, /house guest remove_all
    /// </summary>
    public static class GameActionHouseRemoveAllPermanentGuests
    {
        [GameAction(GameActionType.RemoveAllPermanentGuests)]
        public static void Handle(Session session, in RemoveAllPermanentGuestsMessage message)
        {
            //Console.WriteLine("Received 0x25E - House - RemoveAllPermanentGuests");

            session.Player.HandleActionRemoveAllGuests();
        }
    }
}
