using System.Collections.Generic;

using ACE.Server.Entity;

using BuyMessage = ACE.Networking.Common.Messages.GameActions.GameActionBuy;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionBuyItems
    {
        [GameAction(GameActionType.Buy)]
        public static void Handle(Session session, in BuyMessage message)
        {
            var items = new List<ItemProfile>(message.Items.Count);

            for (var i = 0; i < message.Items.Count; i++)
            {
                // verify amount > 0 here?
                items.Add(new ItemProfile(message.Items[i].Amount, message.Items[i].ObjectId));
            }

            // currency id is set to 0 by default
            // if non-zero, use as alternate currency wcid
            //var altCurrencyWcid = message.AlternateCurrencyId;

            session.Player.HandleActionBuyItem(message.VendorId, items);
        }
    }
}
