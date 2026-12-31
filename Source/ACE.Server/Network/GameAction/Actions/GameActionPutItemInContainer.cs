
using PutItemInContainerMessage = ACE.Networking.Common.Messages.GameActions.GameActionPutItemInContainer;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionPutItemInContainer
    {
        [GameAction(GameActionType.PutItemInContainer)]
        public static void Handle(Session session, in PutItemInContainerMessage message)
        {
            var itemGuid = message.ObjectId;
            var containerGuid = message.ContainerId;
            var placement = message.Slot;

            session.Player.HandleActionPutItemInContainer(itemGuid, containerGuid, placement);
        }
    }
}
