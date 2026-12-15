using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is text, with its value.
    /// </summary>
    public readonly record struct StringPropertyValue(PropertyString Property, string Value) : ITableEntry<StringPropertyValue>
    {
        public static int MinSize => 6;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WriteString16(Value);
        }

        public static StringPropertyValue Read(ref MessageReader reader)
        {
            var property = (PropertyString)reader.ReadUInt32();
            var value = reader.ReadString16();

            return new StringPropertyValue(property, value);
        }
    }
}
