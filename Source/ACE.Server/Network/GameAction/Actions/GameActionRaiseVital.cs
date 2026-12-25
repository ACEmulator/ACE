using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;

using RaiseVitalMessage = ACE.Networking.Common.Messages.GameActions.GameActionRaiseVital;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRaiseVital
    {
        [GameAction(GameActionType.RaiseVital)]
        public static void Handle(Session session, in RaiseVitalMessage message)
        {
            var vital = message.Vital;
            var xpSpent = message.Experience;

            session.Player.HandleActionRaiseVital(vital, xpSpent);
        }
    }
}
