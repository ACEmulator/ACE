using ACE.Server.Managers;

using OpenTradeNegotiationsMessage = ACE.Networking.Common.Messages.GameActions.GameActionOpenTradeNegotiations;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionOpenTradeNegotiations
    {
        [GameAction(GameActionType.OpenTradeNegotiations)]
        public static void Handle(Session session, in OpenTradeNegotiationsMessage message)
        {
            var tradePartnerGuid = message.PartnerId;

            session.Player.HandleActionOpenTradeNegotiations(tradePartnerGuid, true);
        }
    }
}
