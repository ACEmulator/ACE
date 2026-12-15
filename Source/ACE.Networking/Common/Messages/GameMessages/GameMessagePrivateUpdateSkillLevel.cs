using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: the level of a skill.<para />
    /// retail: CM_Qualities::DispatchUI_PrivateUpdateSkillLevel
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same skill.</param>
    public readonly record struct GameMessagePrivateUpdateSkillLevel(byte Sequence, Skill Skill, uint Level) : IGameMessage<GameMessagePrivateUpdateSkillLevel>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdateSkillLevel;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt32(Level);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdateSkillLevel message)
        {
            var sequence = reader.ReadByte();
            var skill = (Skill)reader.ReadUInt32();
            var level = reader.ReadUInt32();

            message = new GameMessagePrivateUpdateSkillLevel(sequence, skill, level);

            return !reader.Failed;
        }
    }
}
