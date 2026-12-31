using System;
using System.Collections.Generic;

using ACE.Server.Network.Structure;

using RentHouseMessage = ACE.Networking.Common.Messages.GameActions.GameActionRentHouse;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Pay rent for a house
    /// </summary>
    public static class GameActionHouseRentHouse
    {
        [GameAction(GameActionType.RentHouse)]
        public static void Handle(Session session, in RentHouseMessage message)
        {
            //Console.WriteLine("Received 0x221 - RentHouse");

            var slumlord = message.SlumlordId;
            var items = new List<uint>(message.Items);   // items being used to pay rent

            session.Player.HandleActionRentHouse(slumlord, items);
        }
    }
}
