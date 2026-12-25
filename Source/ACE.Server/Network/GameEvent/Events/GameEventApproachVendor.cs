using System.Collections;
using System.Collections.Generic;

using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventApproachVendor;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventApproachVendor : GameEventMessage
    {
        public GameEventApproachVendor(Session session, Vendor vendor, uint altCurrencySpent)
            : base(GameEventType.ApproachVendor, GameMessageGroup.UIQueue, session, Build(session, vendor, altCurrencySpent))
        {
        }

        private static byte[] Build(Session session, Vendor vendor, uint altCurrencySpent)
        {
            uint altCurrencyAmount = 0;
            var altCurrencyName = "";

            // if this vendor accepts items as alternate currency, instead of pyreals
            if (vendor.AlternateCurrency != null)
            {
                var altCurrency = DatabaseManager.World.GetCachedWeenie(vendor.AlternateCurrency.Value);

                // the total amount of alternate currency the player currently has
                altCurrencyAmount = (uint)session.Player.GetNumInventoryItemsOfWCID(vendor.AlternateCurrency.Value) + altCurrencySpent;

                altCurrencyName = altCurrency.GetPluralName();
            }

            var profile = new VendorProfile(
                (ItemType)vendor.MerchandiseItemTypes,      // the types of items vendor will purchase
                (uint)vendor.MerchandiseMinValue,
                (uint)vendor.MerchandiseMaxValue,
                vendor.DealMagicalItems ?? false,
                (float)vendor.BuyPrice,
                (float)vendor.SellPrice,
                vendor.AlternateCurrency ?? 0,
                altCurrencyAmount,
                altCurrencyName);

            return BuildEvent(session, new Definition(vendor.Guid.Full, profile, new ItemList(vendor)));
        }

        /// <summary>
        /// Describes each item when it is written. A description is a large structure, and a vendor can have hundreds of items.
        /// </summary>
        private sealed class ItemList : IReadOnlyList<ItemProfile>
        {
            private readonly List<WorldObject> items = new List<WorldObject>();

            public ItemList(Vendor vendor)
            {
                vendor.forEachItem(items.Add);
            }

            public int Count => items.Count;

            public ItemProfile this[int index]
            {
                get
                {
                    var item = items[index];

                    var stackSize = item.VendorShopCreateListStackSize ?? item.StackSize ?? 1; // -1 = unlimited supply

                    // the message has the low 24 bits
                    return new ItemProfile(stackSize << 8 >> 8, item.Guid.Full, item.DescribeWeenie(false));
                }
            }

            public IEnumerator<ItemProfile> GetEnumerator()
            {
                for (var i = 0; i < items.Count; i++)
                    yield return this[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
