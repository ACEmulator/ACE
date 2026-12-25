using ListAllegianceBansMessage = ACE.Networking.Common.Messages.GameActions.GameActionListAllegianceBans;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionListAllegianceBans
    {
        [GameAction(GameActionType.ListAllegianceBans)]
        public static void Handle(Session session, in ListAllegianceBansMessage message)
        {
            session.Player.HandleActionListAllegianceBans();
        }
    }
}
