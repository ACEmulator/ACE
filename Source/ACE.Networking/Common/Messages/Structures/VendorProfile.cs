using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// How a vendor trades: what it buys, at what prices, and what it takes in payment.<para />
    /// retail: VendorProfile::Pack, VendorProfile::UnPack
    /// </summary>
    /// <param name="Categories">The kinds of things that it buys.</param>
    /// <param name="MinValue">The least value of a thing that it buys.</param>
    /// <param name="MaxValue">The most value of a thing that it buys.</param>
    /// <param name="DealsMagic">Whether it buys things with spells on them.</param>
    /// <param name="BuyPrice">What it pays, as a part of the value.</param>
    /// <param name="SellPrice">What it asks, as a part of the value.</param>
    /// <param name="CurrencyClassId">The weenie class of what it takes in place of pyreals, or zero.</param>
    /// <param name="CurrencyAmount">How many of that the character has.</param>
    /// <param name="CurrencyName">The name of more than one of that.</param>
    public readonly record struct VendorProfile(
        ItemType Categories,
        uint MinValue,
        uint MaxValue,
        bool DealsMagic,
        float BuyPrice,
        float SellPrice,
        uint CurrencyClassId,
        uint CurrencyAmount,
        string CurrencyName) : IMessageStructure<VendorProfile>
    {
        public static int MinSize => 34;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Categories);
            writer.WriteUInt32(MinValue);
            writer.WriteUInt32(MaxValue);
            writer.WriteUInt32((uint)(DealsMagic ? 1 : 0));
            writer.WriteSingle(BuyPrice);
            writer.WriteSingle(SellPrice);
            writer.WriteUInt32(CurrencyClassId);
            writer.WriteUInt32(CurrencyAmount);
            writer.WriteString16(CurrencyName);
        }

        public static VendorProfile Read(ref MessageReader reader)
        {
            var categories = (ItemType)reader.ReadUInt32();
            var minValue = reader.ReadUInt32();
            var maxValue = reader.ReadUInt32();
            var dealsMagic = reader.ReadUInt32() != 0;
            var buyPrice = reader.ReadSingle();
            var sellPrice = reader.ReadSingle();
            var currencyClassId = reader.ReadUInt32();
            var currencyAmount = reader.ReadUInt32();
            var currencyName = reader.ReadString16();

            return new VendorProfile(categories, minValue, maxValue, dealsMagic, buyPrice, sellPrice, currencyClassId, currencyAmount, currencyName);
        }
    }
}
