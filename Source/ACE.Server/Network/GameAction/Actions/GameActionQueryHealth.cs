
using QueryHealthMessage = ACE.Networking.Common.Messages.GameActions.GameActionQueryHealth;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionQueryHealth
    {
        [GameAction(GameActionType.QueryHealth)]
        public static void Handle(Session session, in QueryHealthMessage message)
        {
            uint objectGuid = message.ObjectId;

            session.Player.HandleActionQueryHealth(objectGuid);
        }
    }
}
