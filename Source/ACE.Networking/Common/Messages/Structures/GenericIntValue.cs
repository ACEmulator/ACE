namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A whole number among the settings that are kept by number.
    /// </summary>
    public readonly record struct GenericIntValue(uint Id, int Value) : ITableEntry<GenericIntValue>
    {
        public static int MinSize => 8;

        public uint Key => (uint)Id;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Id);
            writer.WriteInt32(Value);
        }

        public static GenericIntValue Read(ref MessageReader reader)
        {
            var id = reader.ReadUInt32();
            var value = reader.ReadInt32();

            return new GenericIntValue(id, value);
        }
    }
}
