using TargetedMeleeAttackMessage = ACE.Networking.Common.Messages.GameActions.GameActionTargetedMeleeAttack;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionTargetedMeleeAttack
    {
        [GameAction(GameActionType.TargetedMeleeAttack)]
        public static void Handle(Session session, in TargetedMeleeAttackMessage message)
        {
            var targetGuid = message.TargetId;
            var attackHeight = (uint)message.Height;
            var powerLevel = message.Power;

            session.Player.HandleActionTargetedMeleeAttack(targetGuid, attackHeight, powerLevel);
        }
    }
}
