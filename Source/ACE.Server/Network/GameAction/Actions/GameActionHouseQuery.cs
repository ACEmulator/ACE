using System;

using HouseQueryMessage = ACE.Networking.Common.Messages.GameActions.GameActionHouseQuery;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Query your house info
    /// </summary>
    public static class GameActionHouseQuery
    {
        [GameAction(GameActionType.HouseQuery)]
        public static void Handle(Session session, in HouseQueryMessage message)
        {
            //Console.WriteLine("Received 0x21E - GameActionHouseQuery");

            session.Player.HandleActionQueryHouse();
        }
    }
}
