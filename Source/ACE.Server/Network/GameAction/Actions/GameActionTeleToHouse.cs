using System;

using TeleToHouseMessage = ACE.Networking.Common.Messages.GameActions.GameActionTeleToHouse;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Teleports you to your house, /house recall
    /// </summary>
    public static class GameActionTeleToHouse
    {
        [GameAction(GameActionType.TeleToHouse)]
        public static void Handle(Session session, in TeleToHouseMessage message)
        {
            //Console.WriteLine("Received 0x262 - TeleToHouse");

            session.Player.HandleActionTeleToHouse();
        }
    }
}
