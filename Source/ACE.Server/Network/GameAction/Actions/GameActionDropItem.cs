
using DropItemMessage = ACE.Networking.Common.Messages.GameActions.GameActionDropItem;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionDropItem
    {
        [GameAction(GameActionType.DropItem)]

        public static void Handle(Session session, in DropItemMessage message)
        {
            var itemGuid = message.ObjectId;

            session.Player.HandleActionDropItem(itemGuid);
        }
    }
}
