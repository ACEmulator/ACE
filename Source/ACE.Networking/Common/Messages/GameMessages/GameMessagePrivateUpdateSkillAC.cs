using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: how far a skill is trained.<para />
    /// Retail servers sent it. Today's ACE.Server has no such message.<para />
    /// retail: CM_Qualities::DispatchUI_PrivateUpdateSkillAC
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same skill.</param>
    public readonly record struct GameMessagePrivateUpdateSkillAC(
        byte Sequence,
        Skill Skill,
        SkillAdvancementClass AdvancementClass) : IGameMessage<GameMessagePrivateUpdateSkillAC>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdateSkillAC;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt32((uint)AdvancementClass);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdateSkillAC message)
        {
            var sequence = reader.ReadByte();
            var skill = (Skill)reader.ReadUInt32();
            var advancementClass = (SkillAdvancementClass)reader.ReadUInt32();

            message = new GameMessagePrivateUpdateSkillAC(sequence, skill, advancementClass);

            return !reader.Failed;
        }
    }
}
