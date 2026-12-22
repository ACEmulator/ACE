using System;

using SetOpenHouseStatusMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetOpenHouseStatus;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Sets your house open status
    /// </summary>
    public static class GameActionHouseSetOpenStatus
    {
        [GameAction(GameActionType.SetOpenHouseStatus)]
        public static void Handle(Session session, in SetOpenHouseStatusMessage message)
        {
            //Console.WriteLine("Received 0x247 - SetOpenHouseStatus");

            var openHouse = message.Open;

            session.Player.HandleActionSetOpenStatus(openHouse);
        }
    }
}
