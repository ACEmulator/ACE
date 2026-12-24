namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A character that the player does not want to hear, with what is not heard from it.
    /// </summary>
    public readonly record struct SquelchedCharacter(uint CharacterId, SquelchInfo Info) : ITableEntry<SquelchedCharacter>
    {
        public static int MinSize => 16;

        public uint Key => (uint)CharacterId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            Info.Write(ref writer);
        }

        public static SquelchedCharacter Read(ref MessageReader reader)
        {
            var characterId = reader.ReadUInt32();
            var info = SquelchInfo.Read(ref reader);

            return new SquelchedCharacter(characterId, info);
        }
    }
}
