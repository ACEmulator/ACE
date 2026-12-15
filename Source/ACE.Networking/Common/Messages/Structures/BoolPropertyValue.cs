using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is true or false, with its value.
    /// </summary>
    public readonly record struct BoolPropertyValue(PropertyBool Property, bool Value) : ITableEntry<BoolPropertyValue>
    {
        public static int MinSize => 8;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32((uint)(Value ? 1 : 0));
        }

        public static BoolPropertyValue Read(ref MessageReader reader)
        {
            var property = (PropertyBool)reader.ReadUInt32();
            var value = reader.ReadUInt32() != 0;

            return new BoolPropertyValue(property, value);
        }
    }
}
