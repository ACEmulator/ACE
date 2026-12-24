using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Buys from a vendor.
    /// </summary>
    /// <param name="AlternateCurrencyId">The class of the thing paid with, when it is not money. Zero for money.</param>
    public readonly record struct GameActionBuy(uint VendorId, IReadOnlyList<ItemProfile> Items, uint AlternateCurrencyId) : IGameAction<GameActionBuy>
    {
        public static GameActionType ActionType => GameActionType.Buy;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(VendorId);
            writer.WriteList(Items);
            writer.WriteUInt32(AlternateCurrencyId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBuy message)
        {
            var vendorId = reader.ReadUInt32();
            var items = reader.ReadList<ItemProfile>();
            var alternateCurrencyId = reader.ReadUInt32();

            message = new GameActionBuy(vendorId, items, alternateCurrencyId);

            return !reader.Failed;
        }
    }
}
