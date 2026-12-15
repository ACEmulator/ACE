using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a skill as it is now.<para />
    /// retail: CM_Qualities::DispatchUI_UpdateSkill
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same skill.</param>
    /// <param name="Ranks">The levels bought with experience.</param>
    /// <param name="AdjustPP">ACE sends 1.</param>
    /// <param name="InitLevel">The levels that the skill started with.</param>
    public readonly record struct GameMessagePublicUpdateSkill(
        byte Sequence,
        uint ObjectId,
        Skill Skill,
        ushort Ranks,
        ushort AdjustPP,
        SkillAdvancementClass AdvancementClass,
        uint ExperienceSpent,
        uint InitLevel,
        uint ResistanceAtLastCheck,
        double LastUsedTime) : IGameMessage<GameMessagePublicUpdateSkill>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdateSkill;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt16(Ranks);
            writer.WriteUInt16(AdjustPP);
            writer.WriteUInt32((uint)AdvancementClass);
            writer.WriteUInt32(ExperienceSpent);
            writer.WriteUInt32(InitLevel);
            writer.WriteUInt32(ResistanceAtLastCheck);
            writer.WriteDouble(LastUsedTime);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdateSkill message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var skill = (Skill)reader.ReadUInt32();
            var ranks = reader.ReadUInt16();
            var adjustPP = reader.ReadUInt16();
            var advancementClass = (SkillAdvancementClass)reader.ReadUInt32();
            var experienceSpent = reader.ReadUInt32();
            var initLevel = reader.ReadUInt32();
            var resistanceAtLastCheck = reader.ReadUInt32();
            var lastUsedTime = reader.ReadDouble();

            message = new GameMessagePublicUpdateSkill(sequence, objectId, skill, ranks, adjustPP, advancementClass, experienceSpent, initLevel, resistanceAtLastCheck, lastUsedTime);

            return !reader.Failed;
        }
    }
}
