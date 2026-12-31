
using DeclineTradeMessage = ACE.Networking.Common.Messages.GameActions.GameActionDeclineTrade;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionDeclineTrade
    {
        [GameAction(GameActionType.DeclineTrade)]
        public static void Handle(Session session, in DeclineTradeMessage message)
        {
            session.Player.HandleActionDeclineTrade(session);
        }
    }
}
