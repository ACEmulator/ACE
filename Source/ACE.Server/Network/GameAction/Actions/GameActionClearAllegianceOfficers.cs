using ClearAllegianceOfficersMessage = ACE.Networking.Common.Messages.GameActions.GameActionClearAllegianceOfficers;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionClearAllegianceOfficers
    {
        [GameAction(GameActionType.ClearAllegianceOfficers)]
        public static void Handle(Session session, in ClearAllegianceOfficersMessage message)
        {
            session.Player.HandleActionClearAllegianceOfficers();
        }
    }
}
