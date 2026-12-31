using ACE.Server.Managers;

using CloseTradeNegotiationsMessage = ACE.Networking.Common.Messages.GameActions.GameActionCloseTradeNegotiations;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionCloseTradeNegotiations
    {
        [GameAction(GameActionType.CloseTradeNegotiations)]
        public static void Handle(Session session, in CloseTradeNegotiationsMessage message)
        {
            var target = PlayerManager.GetOnlinePlayer(session.Player.TradePartner);

            if (target != null)
            {
                session.Player.HandleActionCloseTradeNegotiations();

                //Close the trade window for the trade partner
                target.HandleActionCloseTradeNegotiations();
            }
        }
    }
}
