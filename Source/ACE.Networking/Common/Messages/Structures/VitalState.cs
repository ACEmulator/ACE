namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The health, stamina or mana of a character, before enchantments. The most it can be follows from the attributes and what was bought.<para />
    /// retail: SecondaryAttribute::Pack, SecondaryAttribute::UnPack
    /// </summary>
    /// <param name="Ranks">The levels bought with experience.</param>
    /// <param name="Current">How much the character has right now.</param>
    public readonly record struct VitalState(uint Ranks, uint Initial, uint ExperienceSpent, uint Current) : IMessageStructure<VitalState>
    {
        public static int MinSize => 16;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Ranks);
            writer.WriteUInt32(Initial);
            writer.WriteUInt32(ExperienceSpent);
            writer.WriteUInt32(Current);
        }

        public static VitalState Read(ref MessageReader reader)
        {
            var ranks = reader.ReadUInt32();
            var initial = reader.ReadUInt32();
            var experienceSpent = reader.ReadUInt32();
            var current = reader.ReadUInt32();

            return new VitalState(ranks, initial, experienceSpent, current);
        }
    }
}
