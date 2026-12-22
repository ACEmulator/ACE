using RecallAllegianceHometownMessage = ACE.Networking.Common.Messages.GameActions.GameActionRecallAllegianceHometown;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRecallAllegianceHometown
    {
        [GameAction(GameActionType.RecallAllegianceHometown)]
        public static void Handle(Session session, in RecallAllegianceHometownMessage clientMessage)
        {
            session.Player.HandleActionRecallAllegianceHometown();
        }
    }
}
