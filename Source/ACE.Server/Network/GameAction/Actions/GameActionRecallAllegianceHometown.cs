using ACE.Networking.Common;
using ACE.Networking.Common.GameAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRecallAllegianceHometown
    {
        [GameAction(GameActionType.RecallAllegianceHometown)]
        public static void Handle(ClientMessage clientMessage, Session session)
        {
            session.Player.HandleActionRecallAllegianceHometown();
        }
    }
}
