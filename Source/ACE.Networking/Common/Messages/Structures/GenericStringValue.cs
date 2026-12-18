namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A text among the settings that are kept by number.
    /// </summary>
    public readonly record struct GenericStringValue(uint Id, string Value) : ITableEntry<GenericStringValue>
    {
        public static int MinSize => 6;

        public uint Key => (uint)Id;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Id);
            writer.WriteString16(Value);
        }

        public static GenericStringValue Read(ref MessageReader reader)
        {
            var id = reader.ReadUInt32();
            var value = reader.ReadString16();

            return new GenericStringValue(id, value);
        }
    }
}
