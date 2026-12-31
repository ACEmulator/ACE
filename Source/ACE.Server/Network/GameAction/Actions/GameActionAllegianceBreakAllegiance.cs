
using BreakAllegianceMessage = ACE.Networking.Common.Messages.GameActions.GameActionBreakAllegiance;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAllegianceBreakAllegiance
    {
        [GameAction(GameActionType.BreakAllegiance)]
        public static void Handle(Session session, in BreakAllegianceMessage message)
        {
            var targetGuid = message.TargetId;

            session.Player.HandleActionBreakAllegiance(targetGuid);
        }
    }
}
