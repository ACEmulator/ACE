
using TargetedMissileAttackMessage = ACE.Networking.Common.Messages.GameActions.GameActionTargetedMissileAttack;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionTargetedMissileAttack
    {
        [GameAction(GameActionType.TargetedMissileAttack)]
        public static void Handle(Session session, in TargetedMissileAttackMessage message)
        {
            var targetGuid = message.TargetId;
            var attackHeight = (uint)message.Height;
            var accuracyLevel = message.Accuracy;

            session.Player.HandleActionTargetedMissileAttack(targetGuid, attackHeight, accuracyLevel);
        }
    }
}
