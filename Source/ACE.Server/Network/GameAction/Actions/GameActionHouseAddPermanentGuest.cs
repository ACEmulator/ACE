using ACE.Common.Extensions;

using AddPermanentGuestMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddPermanentGuest;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Adds a guest to your house guest list
    /// </summary>
    public static class GameActionHouseAddPermanentGuest
    {
        [GameAction(GameActionType.AddPermanentGuest)]
        public static void Handle(Session session, in AddPermanentGuestMessage message)
        {
            //Console.WriteLine("Received 0x245 - HouseAddPermanentGuest");

            var guestName = message.GuestName;

            session.Player.HandleActionAddGuest(guestName);
        }
    }
}
