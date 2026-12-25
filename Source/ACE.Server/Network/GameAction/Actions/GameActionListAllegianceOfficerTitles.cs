using ListAllegianceOfficerTitlesMessage = ACE.Networking.Common.Messages.GameActions.GameActionListAllegianceOfficerTitles;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionListAllegianceOfficerTitles
    {
        [GameAction(GameActionType.ListAllegianceOfficerTitles)]
        public static void Handle(Session session, in ListAllegianceOfficerTitlesMessage message)
        {
            session.Player.HandleActionListAllegianceOfficerTitles();
        }
    }
}
