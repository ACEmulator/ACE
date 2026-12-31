using ACE.Entity.Enum;

using GetAndWieldItemMessage = ACE.Networking.Common.Messages.GameActions.GameActionGetAndWieldItem;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionGetAndWieldItem
    {
        [GameAction(GameActionType.GetAndWieldItem)]
        public static void Handle(Session session, in GetAndWieldItemMessage message)
        {
            uint itemGuid = message.ObjectId;
            var location = (EquipMask)message.Location;

            session.Player.HandleActionGetAndWieldItem(itemGuid, location);
        }
    }
}
