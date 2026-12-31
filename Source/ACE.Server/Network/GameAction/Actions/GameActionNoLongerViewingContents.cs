
using NoLongerViewingContentsMessage = ACE.Networking.Common.Messages.GameActions.GameActionNoLongerViewingContents;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionNoLongerViewingContents
    {
        [GameAction(GameActionType.NoLongerViewingContents)]
        public static void Handle(Session session, in NoLongerViewingContentsMessage message)
        {
            var objectGuid = message.ContainerId;

            session.Player.HandleActionNoLongerViewingContents(objectGuid);
        }
    }
}
