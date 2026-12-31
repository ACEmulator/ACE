using ACE.Common.Extensions;

using AddFriendMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddFriend;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAddFriend
    {
        [GameAction(GameActionType.AddFriend)]
        public static void Handle(Session session, in AddFriendMessage message)
        {
            var friendName = message.FriendName.Trim();

            session.Player.HandleActionAddFriend(friendName);
        }
    }
}
