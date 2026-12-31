using ACE.Entity.Enum;

using DoAllegianceHouseActionMessage = ACE.Networking.Common.Messages.GameActions.GameActionDoAllegianceHouseAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionDoAllegianceHouseAction
    {
        [GameAction(GameActionType.DoAllegianceHouseAction)]
        public static void Handle(Session session, in DoAllegianceHouseActionMessage message)
        {
            var action = message.Action;

            session.Player.HandleActionDoAllegianceHouseAction(action);
        }
    }
}
