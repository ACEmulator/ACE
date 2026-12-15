namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A slot of the shortcut bar: an object or a spell.<para />
    /// retail: ShortCutData::Pack
    /// </summary>
    /// <param name="SpellId">The spell in the low 16 bits and its layer in the high 16, or zero for an object.</param>
    public readonly record struct Shortcut(uint Index, uint ObjectId, uint SpellId) : IMessageStructure<Shortcut>
    {
        public static int MinSize => 12;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Index);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32(SpellId);
        }

        public static Shortcut Read(ref MessageReader reader)
        {
            var index = reader.ReadUInt32();
            var objectId = reader.ReadUInt32();
            var spellId = reader.ReadUInt32();

            return new Shortcut(index, objectId, spellId);
        }
    }
}
