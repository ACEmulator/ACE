using ACE.Common.Extensions;

using RemoveAllegianceBanMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveAllegianceBan;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemoveAllegianceBan
    {
        [GameAction(GameActionType.RemoveAllegianceBan)]
        public static void Handle(Session session, in RemoveAllegianceBanMessage message)
        {
            var playerName = message.PlayerName;

            session.Player.HandleActionRemoveAllegianceBan(playerName);
        }
    }
}
