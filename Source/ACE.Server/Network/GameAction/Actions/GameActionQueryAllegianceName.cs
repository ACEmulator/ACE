using QueryAllegianceNameMessage = ACE.Networking.Common.Messages.GameActions.GameActionQueryAllegianceName;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionQueryAllegianceName
    {
        [GameAction(GameActionType.QueryAllegianceName)]
        public static void Handle(Session session, in QueryAllegianceNameMessage message)
        {
            session.Player.HandleActionQueryAllegianceName();
        }
    }
}
