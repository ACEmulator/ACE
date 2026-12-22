using ACE.Common.Extensions;

using SetAllegianceOfficerMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetAllegianceOfficer;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetAllegianceOfficer
    {
        [GameAction(GameActionType.SetAllegianceOfficer)]
        public static void Handle(Session session, in SetAllegianceOfficerMessage message)
        {
            var playerName = message.PlayerName;     // The allegiance officer's name
            var officerLevel = message.Level;

            session.Player.HandleActionSetAllegianceOfficer(playerName, officerLevel);
        }
    }
}
