namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A yes or no among the settings that are kept by number.
    /// </summary>
    public readonly record struct GenericBoolValue(uint Id, bool Value) : ITableEntry<GenericBoolValue>
    {
        public static int MinSize => 8;

        public uint Key => (uint)Id;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Id);
            writer.WriteUInt32((uint)(Value ? 1 : 0));
        }

        public static GenericBoolValue Read(ref MessageReader reader)
        {
            var id = reader.ReadUInt32();
            var value = reader.ReadUInt32() != 0;

            return new GenericBoolValue(id, value);
        }
    }
}
