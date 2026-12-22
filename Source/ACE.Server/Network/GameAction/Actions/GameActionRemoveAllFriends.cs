
using RemoveAllFriendsMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveAllFriends;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemoveAllFriends
    {
        [GameAction(GameActionType.RemoveAllFriends)]
        public static void Handle(Session session, in RemoveAllFriendsMessage message)
        {
            session.Player.HandleActionRemoveAllFriends();
        }
    }
}
