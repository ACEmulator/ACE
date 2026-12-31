
using DisplayPlayerConsentListMessage = ACE.Networking.Common.Messages.GameActions.GameActionDisplayPlayerConsentList;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionDisplayPlayerConsentList
    {
        [GameAction(GameActionType.DisplayPlayerConsentList)]
        public static void Handle(Session session, in DisplayPlayerConsentListMessage message)
        {
            session.Player.HandleActionDisplayPlayerConsentList();
        }
    }
}
