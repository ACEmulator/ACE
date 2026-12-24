using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is a large whole number, with its value.
    /// </summary>
    public readonly record struct Int64PropertyValue(PropertyInt64 Property, long Value) : ITableEntry<Int64PropertyValue>
    {
        public static int MinSize => 12;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WriteInt64(Value);
        }

        public static Int64PropertyValue Read(ref MessageReader reader)
        {
            var property = (PropertyInt64)reader.ReadUInt32();
            var value = reader.ReadInt64();

            return new Int64PropertyValue(property, value);
        }
    }
}
