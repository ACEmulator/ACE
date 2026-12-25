
using RemoveFriendMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveFriend;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemoveFriend
    {
        [GameAction(GameActionType.RemoveFriend)]
        public static void Handle(Session session, in RemoveFriendMessage message)
        {
            uint friendGuid = message.FriendId;

            session.Player.HandleActionRemoveFriend(friendGuid);
        }
    }
}
