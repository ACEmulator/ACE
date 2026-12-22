using ListAllegianceOfficersMessage = ACE.Networking.Common.Messages.GameActions.GameActionListAllegianceOfficers;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionListAllegianceOfficers
    {
        [GameAction(GameActionType.ListAllegianceOfficers)]
        public static void Handle(Session session, in ListAllegianceOfficersMessage message)
        {
            session.Player.HandleActionListAllegianceOfficers();
        }
    }
}
