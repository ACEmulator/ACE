using System;

using ACE.Entity.Enum;

using QueryBirthMessage = ACE.Networking.Common.Messages.GameActions.GameActionQueryBirth;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionQueryBirth
    {
        [GameAction(GameActionType.QueryBirth)]
        public static void Handle(Session session, in QueryBirthMessage message)
        {
            var target = message.ObjectId;  // the character asked about, 0 for the player's own. unused
            DateTime playerDOB = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
            playerDOB = playerDOB.AddSeconds(session.Player.CreationTimestamp.Value).ToLocalTime();

            var dobEvent = new GameMessages.Messages.GameMessageSystemChat($"You were born on {playerDOB:M/d/yyyy h:mm:ss tt}.", ChatMessageType.Broadcast);

            session.Network.EnqueueSend(dobEvent);
        }
    }
}
