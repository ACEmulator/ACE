using ACE.Common.Extensions;

using RemoveAllegianceOfficerMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveAllegianceOfficer;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemoveAllegianceOfficer
    {
        [GameAction(GameActionType.RemoveAllegianceOfficer)]
        public static void Handle(Session session, in RemoveAllegianceOfficerMessage message)
        {
            var officerName = message.PlayerName;

            session.Player.HandleActionRemoveAllegianceOfficer(officerName);
        }
    }
}
