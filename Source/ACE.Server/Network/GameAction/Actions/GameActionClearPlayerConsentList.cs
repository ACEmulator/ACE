using ClearPlayerConsentListMessage = ACE.Networking.Common.Messages.GameActions.GameActionClearPlayerConsentList;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionClearPlayerConsentList
    {
        [GameAction(GameActionType.ClearPlayerConsentList)]
        public static void Handle(Session session, in ClearPlayerConsentListMessage message)
        {
            session.Player.HandleActionClearPlayerConsentList();
        }
    }
}
