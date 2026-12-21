namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A lock of a fellowship, which keeps it as it is for a quest.
    /// </summary>
    public readonly record struct FellowshipLock(
        string Name,
        uint Unknown1,
        uint Unknown2,
        uint Unknown3,
        uint Timestamp,
        uint Sequence) : IMessageStructure<FellowshipLock>
    {
        public static int MinSize => 24;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Name);
            writer.WriteUInt32(Unknown1);
            writer.WriteUInt32(Unknown2);
            writer.WriteUInt32(Unknown3);
            writer.WriteUInt32(Timestamp);
            writer.WriteUInt32(Sequence);
        }

        public static FellowshipLock Read(ref MessageReader reader)
        {
            var name = reader.ReadString16();
            var unknown1 = reader.ReadUInt32();
            var unknown2 = reader.ReadUInt32();
            var unknown3 = reader.ReadUInt32();
            var timestamp = reader.ReadUInt32();
            var sequence = reader.ReadUInt32();

            return new FellowshipLock(name, unknown1, unknown2, unknown3, timestamp, sequence);
        }
    }
}
