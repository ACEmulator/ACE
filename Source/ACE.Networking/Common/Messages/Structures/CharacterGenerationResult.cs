using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The character that a player made on the client's screens of character creation.<para />
    /// It ends with a sum of some of its fields, which is written from them and checked when it is read.<para />
    /// retail: ACCharGenResult::CG_Pack, ACCharGenResult::CG_UnPack
    /// </summary>
    /// <param name="Gender">1 or 2.</param>
    /// <param name="Template">The place of the chosen profession in the heritage's list of them.</param>
    /// <param name="Slot">The character's place in the character list, from 0.</param>
    /// <param name="ClassId">The weenie class of the character.</param>
    /// <param name="Skills">How far each skill is trained, by the number of the skill.</param>
    /// <param name="StartArea">The place of the chosen town in the dat file's list of them.</param>
    public readonly record struct CharacterGenerationResult(
        HeritageGroup Heritage,
        uint Gender,
        CharacterAppearance Appearance,
        int Template,
        uint Strength,
        uint Endurance,
        uint Coordination,
        uint Quickness,
        uint Focus,
        uint Self,
        uint Slot,
        uint ClassId,
        IReadOnlyList<SkillAdvancementClass> Skills,
        string Name,
        uint StartArea,
        bool IsAdmin,
        bool IsEnvoy) : IMessageStructure<CharacterGenerationResult>
    {
        // The only layout that the client and the server know
        private const uint Layout = 1;

        public static int MinSize => 176;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Layout);
            writer.WriteUInt32((uint)Heritage);
            writer.WriteUInt32(Gender);
            Appearance.Write(ref writer);
            writer.WriteInt32(Template);
            writer.WriteUInt32(Strength);
            writer.WriteUInt32(Endurance);
            writer.WriteUInt32(Coordination);
            writer.WriteUInt32(Quickness);
            writer.WriteUInt32(Focus);
            writer.WriteUInt32(Self);
            writer.WriteUInt32(Slot);
            writer.WriteUInt32(ClassId);

            var count = Skills?.Count ?? 0;

            writer.WriteInt32(count);

            for (var i = 0; i < count; i++)
                writer.WriteUInt32((uint)Skills[i]);

            writer.WriteString16(Name);
            writer.WriteUInt32(StartArea);
            writer.WriteUInt32(IsAdmin ? 1u : 0u);
            writer.WriteUInt32(IsEnvoy ? 1u : 0u);
            writer.WriteUInt32(Checksum());
        }

        public static CharacterGenerationResult Read(ref MessageReader reader)
        {
            if (reader.ReadUInt32() != Layout)
                reader.Fail();

            var heritage = (HeritageGroup)reader.ReadUInt32();
            var gender = reader.ReadUInt32();
            var appearance = CharacterAppearance.Read(ref reader);
            var template = reader.ReadInt32();
            var strength = reader.ReadUInt32();
            var endurance = reader.ReadUInt32();
            var coordination = reader.ReadUInt32();
            var quickness = reader.ReadUInt32();
            var focus = reader.ReadUInt32();
            var self = reader.ReadUInt32();
            var slot = reader.ReadUInt32();
            var classId = reader.ReadUInt32();

            var skills = new SkillAdvancementClass[reader.ReadCount(4)];

            for (var i = 0; i < skills.Length; i++)
                skills[i] = (SkillAdvancementClass)reader.ReadUInt32();

            var name = reader.ReadString16();
            var startArea = reader.ReadUInt32();
            var isAdmin = reader.ReadUInt32() != 0;
            var isEnvoy = reader.ReadUInt32() != 0;

            var character = new CharacterGenerationResult(
                heritage, gender, appearance, template, strength, endurance, coordination, quickness, focus, self, slot, classId, skills, name, startArea, isAdmin, isEnvoy);

            if (reader.ReadUInt32() != character.Checksum())
                reader.Fail();

            return character;
        }

        /// <summary>
        /// The heritage, the gender, the profession, the six attributes and the choices of the appearance,
        /// without the colours of the clothes and without the shades.
        /// </summary>
        private uint Checksum()
        {
            unchecked
            {
                return (uint)Heritage + Gender
                    + Appearance.Eyes + Appearance.Nose + Appearance.Mouth + Appearance.HairColor + Appearance.EyeColor + Appearance.HairStyle
                    + Appearance.HeadgearStyle + Appearance.ShirtStyle + Appearance.TrousersStyle + Appearance.FootwearStyle
                    + (uint)Template + Strength + Endurance + Coordination + Quickness + Focus + Self;
            }
        }
    }
}
