
using GiveObjectRequestMessage = ACE.Networking.Common.Messages.GameActions.GameActionGiveObjectRequest;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionGiveObjectRequest
    {
        [GameAction(GameActionType.GiveObjectRequest)]
        public static void Handle(Session session, in GiveObjectRequestMessage message)
        {
            uint targetGuid = message.TargetId;
            uint objectGuid = message.ObjectId;
            int amount = message.Amount;

            session.Player.HandleActionGiveObjectRequest(targetGuid, objectGuid, amount);
        }
    }
}
