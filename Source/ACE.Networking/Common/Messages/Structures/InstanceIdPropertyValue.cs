using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is the id of another object, with its value.
    /// </summary>
    public readonly record struct InstanceIdPropertyValue(PropertyInstanceId Property, uint Value) : ITableEntry<InstanceIdPropertyValue>
    {
        public static int MinSize => 8;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32(Value);
        }

        public static InstanceIdPropertyValue Read(ref MessageReader reader)
        {
            var property = (PropertyInstanceId)reader.ReadUInt32();
            var value = reader.ReadUInt32();

            return new InstanceIdPropertyValue(property, value);
        }
    }
}
