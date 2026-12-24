namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One of the things that a house costs to buy or to keep, and how much of it has been paid.<para />
    /// retail: HousePayment::Pack, HousePayment::UnPack
    /// </summary>
    /// <param name="Amount">How many are asked.</param>
    /// <param name="Paid">How many have been paid.</param>
    /// <param name="ClassId">The weenie class of the thing.</param>
    /// <param name="PluralName">Empty for a name that only needs an s.</param>
    public readonly record struct HousePayment(int Amount, int Paid, uint ClassId, string Name, string PluralName) : IMessageStructure<HousePayment>
    {
        public static int MinSize => 16;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteInt32(Amount);
            writer.WriteInt32(Paid);
            writer.WriteUInt32(ClassId);
            writer.WriteString16(Name);
            writer.WriteString16(PluralName);
        }

        public static HousePayment Read(ref MessageReader reader)
        {
            var amount = reader.ReadInt32();
            var paid = reader.ReadInt32();
            var classId = reader.ReadUInt32();
            var name = reader.ReadString16();
            var pluralName = reader.ReadString16();

            return new HousePayment(amount, paid, classId, name, pluralName);
        }
    }
}
