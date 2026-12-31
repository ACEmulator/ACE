
using AddToTradeMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddToTrade;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAddToTrade
    {
        [GameAction(GameActionType.AddToTrade)]
        public static void Handle(Session session, in AddToTradeMessage message)
        {
            var itemGuid = message.ObjectId;
            var tradeSlot = message.Slot;

            session.Player.HandleActionAddToTrade(itemGuid, tradeSlot);
        }
    }
}
