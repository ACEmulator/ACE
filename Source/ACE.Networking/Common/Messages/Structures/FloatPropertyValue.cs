using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is a number with a fraction, with its value.
    /// </summary>
    public readonly record struct FloatPropertyValue(PropertyFloat Property, double Value) : ITableEntry<FloatPropertyValue>
    {
        public static int MinSize => 12;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WriteDouble(Value);
        }

        public static FloatPropertyValue Read(ref MessageReader reader)
        {
            var property = (PropertyFloat)reader.ReadUInt32();
            var value = reader.ReadDouble();

            return new FloatPropertyValue(property, value);
        }
    }
}
