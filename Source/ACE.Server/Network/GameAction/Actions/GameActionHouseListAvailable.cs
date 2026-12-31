using System;

using ACE.Entity.Enum;

using ListAvailableHousesMessage = ACE.Networking.Common.Messages.GameActions.GameActionListAvailableHouses;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// List available houses - /house available
    /// </summary>
    public static class GameActionHouseListAvailable
    {
        [GameAction(GameActionType.ListAvailableHouses)]
        public static void Handle(Session session, in ListAvailableHousesMessage message)
        {
            //Console.WriteLine("Received 0x270 - ListAvailableHouses");

            // type of house being listed
            var houseType = message.Type;

            session.Player.HandleActionListAvailable(houseType);
        }
    }
}
