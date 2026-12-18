namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A number with a fraction among the settings that are kept by number.
    /// </summary>
    public readonly record struct GenericFloatValue(uint Id, double Value) : ITableEntry<GenericFloatValue>
    {
        public static int MinSize => 12;

        public uint Key => (uint)Id;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Id);
            writer.WriteDouble(Value);
        }

        public static GenericFloatValue Read(ref MessageReader reader)
        {
            var id = reader.ReadUInt32();
            var value = reader.ReadDouble();

            return new GenericFloatValue(id, value);
        }
    }
}
