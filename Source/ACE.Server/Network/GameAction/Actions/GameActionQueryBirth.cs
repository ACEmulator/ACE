using System;

using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionQueryBirth
    {
        [GameAction(GameActionType.QueryBirth)]
        public static void Handle(ClientMessage message, Session session)
        {
            var target = message.Payload.ReadUInt32();  // the character asked about, 0 for the player's own. unused
            DateTime playerDOB = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
            playerDOB = playerDOB.AddSeconds(session.Player.CreationTimestamp.Value).ToLocalTime();

            var dobEvent = new GameMessages.Messages.GameMessageSystemChat($"You were born on {playerDOB:M/d/yyyy h:mm:ss tt}.", ChatMessageType.Broadcast);

            session.Network.EnqueueSend(dobEvent);
        }
    }
}
