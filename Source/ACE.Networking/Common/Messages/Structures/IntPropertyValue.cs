using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is a whole number, with its value.
    /// </summary>
    public readonly record struct IntPropertyValue(PropertyInt Property, int Value) : ITableEntry<IntPropertyValue>
    {
        public static int MinSize => 8;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WriteInt32(Value);
        }

        public static IntPropertyValue Read(ref MessageReader reader)
        {
            var property = (PropertyInt)reader.ReadUInt32();
            var value = reader.ReadInt32();

            return new IntPropertyValue(property, value);
        }
    }
}
