using ACE.Common.Extensions;

using RemoveFromPlayerConsentListMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveFromPlayerConsentList;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemoveFromPlayerConsentList
    {
        [GameAction(GameActionType.RemoveFromPlayerConsentList)]
        public static void Handle(Session session, in RemoveFromPlayerConsentListMessage message)
        {
            // the granter we are removing from consent list
            var playerName = message.PlayerName;

            session.Player.HandleActionRemoveFromPlayerConsentList(playerName);
        }
    }
}
