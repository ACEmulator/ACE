
using SwearAllegianceMessage = ACE.Networking.Common.Messages.GameActions.GameActionSwearAllegiance;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAllegianceSwearAllegiance
    {
        [GameAction(GameActionType.SwearAllegiance)]
        public static void Handle(Session session, in SwearAllegianceMessage message)
        {
            var targetGuid = message.TargetId;

            session.Player.HandleActionSwearAllegiance(targetGuid);
        }
    }
}
