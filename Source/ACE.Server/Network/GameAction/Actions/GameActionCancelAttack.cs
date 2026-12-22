using ACE.Entity;

using CancelAttackMessage = ACE.Networking.Common.Messages.GameActions.GameActionCancelAttack;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionCancelAttack
    {
        [GameAction(GameActionType.CancelAttack)]
        public static void Handle(Session session, in CancelAttackMessage message)
        {
            session.Player.HandleActionCancelAttack();
        }
    }
}
