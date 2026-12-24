using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: the level of a skill.<para />
    /// retail: CM_Qualities::DispatchUI_UpdateSkillLevel
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same skill.</param>
    public readonly record struct GameMessagePublicUpdateSkillLevel(
        byte Sequence,
        uint ObjectId,
        Skill Skill,
        uint Level) : IGameMessage<GameMessagePublicUpdateSkillLevel>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdateSkillLevel;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt32(Level);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdateSkillLevel message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var skill = (Skill)reader.ReadUInt32();
            var level = reader.ReadUInt32();

            message = new GameMessagePublicUpdateSkillLevel(sequence, objectId, skill, level);

            return !reader.Failed;
        }
    }
}
