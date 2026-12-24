using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One of the things that a container holds.<para />
    /// retail: ContentProfile::Pack
    /// </summary>
    /// <param name="Type">Whether it is a container itself, a pack of foci or neither.</param>
    public readonly record struct ContentProfile(uint ObjectId, ContainerType Type) : IMessageStructure<ContentProfile>
    {
        public static int MinSize => 8;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Type);
        }

        public static ContentProfile Read(ref MessageReader reader)
        {
            var objectId = reader.ReadUInt32();
            var type = (ContainerType)reader.ReadUInt32();

            return new ContentProfile(objectId, type);
        }
    }
}
