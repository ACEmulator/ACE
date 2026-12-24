using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// An object that another holds, as a hand holds a weapon.
    /// </summary>
    /// <param name="Location">Where on the holder.</param>
    public readonly record struct ChildObject(uint ObjectId, ParentLocation Location) : IMessageStructure<ChildObject>
    {
        public static int MinSize => 8;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Location);
        }

        public static ChildObject Read(ref MessageReader reader)
        {
            var objectId = reader.ReadUInt32();
            var location = (ParentLocation)reader.ReadUInt32();

            return new ChildObject(objectId, location);
        }
    }
}
