namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One of the six attributes of a character, before enchantments. Its value is what the character began with and what was bought.<para />
    /// retail: Attribute::Pack, Attribute::UnPack
    /// </summary>
    /// <param name="Ranks">The levels bought with experience.</param>
    /// <param name="Initial">The value that the character was created with.</param>
    public readonly record struct AttributeState(uint Ranks, uint Initial, uint ExperienceSpent) : IMessageStructure<AttributeState>
    {
        public static int MinSize => 12;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Ranks);
            writer.WriteUInt32(Initial);
            writer.WriteUInt32(ExperienceSpent);
        }

        public static AttributeState Read(ref MessageReader reader)
        {
            var ranks = reader.ReadUInt32();
            var initial = reader.ReadUInt32();
            var experienceSpent = reader.ReadUInt32();

            return new AttributeState(ranks, initial, experienceSpent);
        }
    }
}
