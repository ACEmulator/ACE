using ClearAllegianceNameMessage = ACE.Networking.Common.Messages.GameActions.GameActionClearAllegianceName;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionClearAllegianceName
    {
        [GameAction(GameActionType.ClearAllegianceName)]
        public static void Handle(Session session, in ClearAllegianceNameMessage message)
        {
            session.Player.HandleActionClearAllegianceName();
        }
    }
}
