using ACE.Entity.Enum;

using DoAllegianceLockActionMessage = ACE.Networking.Common.Messages.GameActions.GameActionDoAllegianceLockAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionDoAllegianceLockAction
    {
        [GameAction(GameActionType.DoAllegianceLockAction)]
        public static void Handle(Session session, in DoAllegianceLockActionMessage message)
        {
            var action = message.Action;

            session.Player.HandleActionDoAllegianceLockAction(action);
        }
    }
}
