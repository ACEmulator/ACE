
using IdentifyObjectMessage = ACE.Networking.Common.Messages.GameActions.GameActionIdentifyObject;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionIdentifyObject
    {
        [GameAction(GameActionType.IdentifyObject)]
        public static void Handle(Session session, in IdentifyObjectMessage message)
        {
            var objectGuid = message.ObjectId;

            session.Player.HandleActionIdentifyObject(objectGuid);
        }
    }
}
