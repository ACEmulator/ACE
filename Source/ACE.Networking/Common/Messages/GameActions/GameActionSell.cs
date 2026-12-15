using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Sells to a vendor.
    /// </summary>
    public readonly record struct GameActionSell(uint VendorId, IReadOnlyList<ItemProfile> Items) : IGameAction<GameActionSell>
    {
        public static GameActionType ActionType => GameActionType.Sell;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(VendorId);
            writer.WriteList(Items);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSell message)
        {
            var vendorId = reader.ReadUInt32();
            var items = reader.ReadList<ItemProfile>();

            message = new GameActionSell(vendorId, items);

            return !reader.Failed;
        }
    }
}
