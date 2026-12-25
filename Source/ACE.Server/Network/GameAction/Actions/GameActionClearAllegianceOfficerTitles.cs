using ClearAllegianceOfficerTitlesMessage = ACE.Networking.Common.Messages.GameActions.GameActionClearAllegianceOfficerTitles;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionClearAllegianceOfficerTitles
    {
        [GameAction(GameActionType.ClearAllegianceOfficerTitles)]
        public static void Handle(Session session, in ClearAllegianceOfficerTitlesMessage message)
        {
            session.Player.HandleActionClearAllegianceOfficerTitles();
        }
    }
}
