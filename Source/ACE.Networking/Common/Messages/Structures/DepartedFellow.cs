namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A character that has left a fellowship that is locked, and may come back to it.
    /// </summary>
    public readonly record struct DepartedFellow(uint CharacterId, int Time) : ITableEntry<DepartedFellow>
    {
        public static int MinSize => 8;

        public uint Key => (uint)CharacterId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            writer.WriteInt32(Time);
        }

        public static DepartedFellow Read(ref MessageReader reader)
        {
            var characterId = reader.ReadUInt32();
            var time = reader.ReadInt32();

            return new DepartedFellow(characterId, time);
        }
    }
}
