using ACE.Server.Managers;

using ResetTradeMessage = ACE.Networking.Common.Messages.GameActions.GameActionResetTrade;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionResetTrade
    {
        [GameAction(GameActionType.ResetTrade)]
        public static void Handle(Session session, in ResetTradeMessage message)
        {
            var whoReset = session.Player.Guid;

            var target = PlayerManager.GetOnlinePlayer(session.Player.TradePartner);

            if (target != null)
            {
                session.Player.HandleActionResetTrade(whoReset);

                //Send GameEvent to reset partner's trade window
                target.HandleActionResetTrade(whoReset);
            }
        }
    }
}
