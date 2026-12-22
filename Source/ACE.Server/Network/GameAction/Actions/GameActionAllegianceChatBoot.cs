using ACE.Common.Extensions;

using AllegianceChatBootMessage = ACE.Networking.Common.Messages.GameActions.GameActionAllegianceChatBoot;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAllegianceChatBoot
    {
        [GameAction(GameActionType.AllegianceChatBoot)]
        public static void Handle(Session session, in AllegianceChatBootMessage message)
        {
            var playerName = message.PlayerName;
            var reason = message.Reason;

            session.Player.HandleActionAllegianceChatBoot(playerName, reason);
        }
    }
}
