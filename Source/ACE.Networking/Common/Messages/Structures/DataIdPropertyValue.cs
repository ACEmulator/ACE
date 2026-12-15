using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is the id of a dat file, with its value.
    /// </summary>
    public readonly record struct DataIdPropertyValue(PropertyDataId Property, uint Value) : ITableEntry<DataIdPropertyValue>
    {
        public static int MinSize => 8;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32(Value);
        }

        public static DataIdPropertyValue Read(ref MessageReader reader)
        {
            var property = (PropertyDataId)reader.ReadUInt32();
            var value = reader.ReadUInt32();

            return new DataIdPropertyValue(property, value);
        }
    }
}
