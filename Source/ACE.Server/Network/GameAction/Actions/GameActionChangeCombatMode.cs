using ACE.Entity.Enum;

using ChangeCombatModeMessage = ACE.Networking.Common.Messages.GameActions.GameActionChangeCombatMode;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionChangeCombatMode
    {
        [GameAction(GameActionType.ChangeCombatMode)]
        public static void Handle(Session session, in ChangeCombatModeMessage message)
        {
            uint newCombatMode = (uint)message.Mode;

            session.Player.HandleActionChangeCombatMode((CombatMode)newCombatMode);
        }
    }
}
