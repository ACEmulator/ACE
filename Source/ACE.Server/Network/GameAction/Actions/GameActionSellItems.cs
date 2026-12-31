using System.Collections.Generic;

using ACE.Server.Entity;

using SellMessage = ACE.Networking.Common.Messages.GameActions.GameActionSell;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSellItems
    {
        [GameAction(GameActionType.Sell)]
        public static void Handle(Session session, in SellMessage message)
        {
            var items = new List<ItemProfile>(message.Items.Count);

            for (var i = 0; i < message.Items.Count; i++)
                items.Add(new ItemProfile(message.Items[i].Amount, message.Items[i].ObjectId));

            session.Player.HandleActionSellItem(message.VendorId, items);
        }
    }
}
