using System;

using BootEveryoneMessage = ACE.Networking.Common.Messages.GameActions.GameActionBootEveryone;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Boots everyone from your house, /house boot -all
    /// </summary>
    public static class GameActionHouseBootEveryone
    {
        [GameAction(GameActionType.BootEveryone)]
        public static void Handle(Session session, in BootEveryoneMessage message)
        {
            //Console.WriteLine("Received 0x25F - House - BootEveryone");

            session.Player.HandleActionBootAll();
        }
    }
}
