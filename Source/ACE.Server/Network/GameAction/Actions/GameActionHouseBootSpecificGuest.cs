using ACE.Common.Extensions;

using BootSpecificHouseGuestMessage = ACE.Networking.Common.Messages.GameActions.GameActionBootSpecificHouseGuest;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Boots a specific player from your house, /house boot
    /// </summary>
    public static class GameActionHouseBootSpecificGuest
    {
        [GameAction(GameActionType.BootSpecificHouseGuest)]
        public static void Handle(Session session, in BootSpecificHouseGuestMessage message)
        {
            //Console.WriteLine("Received 0x24A - BootSpecificHouseGuest");

            var playerName = message.PlayerName;   // player name to boot from your house

            session.Player.HandleActionBoot(playerName);
        }
    }
}
