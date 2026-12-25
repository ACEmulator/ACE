using System;

using ACE.Server.Network.GameEvent.Events;

using AbandonHouseMessage = ACE.Networking.Common.Messages.GameActions.GameActionAbandonHouse;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionHouseAbandon
    {
        [GameAction(GameActionType.AbandonHouse)]
        public static void Handle(Session session, in AbandonHouseMessage message)
        {
            //Console.WriteLine("Received 0x21F - AbandonHouse");

            session.Player.HandleActionAbandonHouse();
        }
    }
}
