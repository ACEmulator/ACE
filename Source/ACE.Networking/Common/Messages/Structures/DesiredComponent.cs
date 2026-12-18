namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// How many of a spell component the character wants to carry, for buying up to that number from a vendor.
    /// </summary>
    /// <param name="ClassId">The weenie class of the component.</param>
    public readonly record struct DesiredComponent(uint ClassId, int Amount) : ITableEntry<DesiredComponent>
    {
        public static int MinSize => 8;

        public uint Key => (uint)ClassId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ClassId);
            writer.WriteInt32(Amount);
        }

        public static DesiredComponent Read(ref MessageReader reader)
        {
            var classId = reader.ReadUInt32();
            var amount = reader.ReadInt32();

            return new DesiredComponent(classId, amount);
        }
    }
}
