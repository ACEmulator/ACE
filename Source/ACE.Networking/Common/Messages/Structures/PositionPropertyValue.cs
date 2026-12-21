using ACE.Entity;
using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A property of an object that is a place in the world, with its value.
    /// </summary>
    public readonly record struct PositionPropertyValue(PositionType Property, WorldPosition Value) : ITableEntry<PositionPropertyValue>
    {
        public static int MinSize => 36;

        public uint Key => (uint)Property;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Property);
            writer.WritePosition(Value);
        }

        public static PositionPropertyValue Read(ref MessageReader reader)
        {
            var property = (PositionType)reader.ReadUInt32();
            var value = reader.ReadPosition();

            return new PositionPropertyValue(property, value);
        }
    }
}
