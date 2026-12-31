using System;

using TeleToMansionMessage = ACE.Networking.Common.Messages.GameActions.GameActionTeleToMansion;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Teleports player to their allegiance housing, /house mansion_recall
    /// </summary>
    public static class GameActionTeleToMansion
    {
        [GameAction(GameActionType.TeleToMansion)]
        public static void Handle(Session session, in TeleToMansionMessage message)
        {
            //Console.WriteLine("Received 0x278 - TeleToMansion");
            session.Player.HandleActionTeleToMansion();
        }
    }
}
