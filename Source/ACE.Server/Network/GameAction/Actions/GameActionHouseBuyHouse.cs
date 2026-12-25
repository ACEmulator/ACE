using System;
using System.Collections.Generic;

using ACE.Server.Network.Structure;

using BuyHouseMessage = ACE.Networking.Common.Messages.GameActions.GameActionBuyHouse;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Purchase a house
    /// </summary>
    public static class GameActionHouseBuyHouse
    {
        [GameAction(GameActionType.BuyHouse)]
        public static void Handle(Session session, in BuyHouseMessage message)
        {
            //Console.WriteLine("Received 0x21C - BuyHouse");

            var slumlord = message.SlumlordId;
            var items = new List<uint>(message.Items);

            session.Player.HandleActionBuyHouse(slumlord, items);
        }
    }
}
