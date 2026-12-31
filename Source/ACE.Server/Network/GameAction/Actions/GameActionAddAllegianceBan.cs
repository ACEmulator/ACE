using ACE.Common.Extensions;

using AddAllegianceBanMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddAllegianceBan;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAddAllegianceBan
    {
        [GameAction(GameActionType.AddAllegianceBan)]
        public static void Handle(Session session, in AddAllegianceBanMessage message)
        {
            var playerName = message.PlayerName;

            session.Player.HandleActionAddAllegianceBan(playerName);
        }
    }
}
