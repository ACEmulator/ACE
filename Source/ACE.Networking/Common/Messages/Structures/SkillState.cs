using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One of the skills of a character, before enchantments.<para />
    /// retail: Skill::Pack, Skill::UnPack
    /// </summary>
    /// <param name="Ranks">The levels bought with experience.</param>
    /// <param name="Advancement">Whether the skill is trained or specialized.</param>
    /// <param name="Initial">The levels that the skill has for free, from being trained or specialized.</param>
    /// <param name="ResistanceAtLastCheck">The difficulty of what the skill was last used on.</param>
    /// <param name="SecondsSinceLastUse">How long before the message was sent the skill was last used.</param>
    public readonly record struct SkillState(
        Skill Skill,
        ushort Ranks,
        SkillAdvancementClass Advancement,
        uint ExperienceSpent,
        uint Initial,
        uint ResistanceAtLastCheck,
        double SecondsSinceLastUse) : ITableEntry<SkillState>
    {
        // Above the ranks, the number of the layout. From 1 on, the free levels are sent apart from the experience.
        private const ushort Layout = 1;

        public static int MinSize => 32;

        public uint Key => (uint)Skill;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt16(Ranks);
            writer.WriteUInt16(Layout);
            writer.WriteUInt32((uint)Advancement);
            writer.WriteUInt32(ExperienceSpent);
            writer.WriteUInt32(Initial);
            writer.WriteUInt32(ResistanceAtLastCheck);
            writer.WriteDouble(SecondsSinceLastUse);
        }

        public static SkillState Read(ref MessageReader reader)
        {
            var skill = (Skill)reader.ReadUInt32();
            var ranks = reader.ReadUInt16();

            if (reader.ReadUInt16() != Layout)
                reader.Fail();

            var advancement = (SkillAdvancementClass)reader.ReadUInt32();
            var experienceSpent = reader.ReadUInt32();
            var initial = reader.ReadUInt32();
            var resistanceAtLastCheck = reader.ReadUInt32();
            var secondsSinceLastUse = reader.ReadDouble();

            return new SkillState(skill, ranks, advancement, experienceSpent, initial, resistanceAtLastCheck, secondsSinceLastUse);
        }
    }
}
