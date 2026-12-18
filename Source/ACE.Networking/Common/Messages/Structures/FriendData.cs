using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One of the friends of the player's character.<para />
    /// retail: FriendData::Pack
    /// </summary>
    /// <param name="Friends">The friends of this friend.</param>
    /// <param name="FriendOf">The characters that have this friend as theirs.</param>
    public readonly record struct FriendData(
        uint Id,
        bool IsOnline,
        bool AppearsOffline,
        string Name,
        IReadOnlyList<uint> Friends,
        IReadOnlyList<uint> FriendOf) : IMessageStructure<FriendData>
    {
        public static int MinSize => 22;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Id);
            writer.WriteUInt32((uint)(IsOnline ? 1 : 0));
            writer.WriteUInt32((uint)(AppearsOffline ? 1 : 0));
            writer.WriteString16(Name);
            writer.WriteUInt32List(Friends);
            writer.WriteUInt32List(FriendOf);
        }

        public static FriendData Read(ref MessageReader reader)
        {
            var id = reader.ReadUInt32();
            var isOnline = reader.ReadUInt32() != 0;
            var appearsOffline = reader.ReadUInt32() != 0;
            var name = reader.ReadString16();
            var friends = reader.ReadUInt32List();
            var friendOf = reader.ReadUInt32List();

            return new FriendData(id, isOnline, appearsOffline, name, friends, friendOf);
        }
    }
}
