using ACE.Entity;
using ACE.Networking.Common;
using ACE.Networking.Common.GameAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionCancelAttack
    {
        [GameAction(GameActionType.CancelAttack)]
        public static void Handle(ClientMessage message, Session session)
        {
            session.Player.HandleActionCancelAttack();
        }
    }
}
