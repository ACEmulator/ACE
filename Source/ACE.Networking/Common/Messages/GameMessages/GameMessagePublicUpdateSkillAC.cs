using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: how far a skill is trained.<para />
    /// Retail servers sent it. Today's ACE.Server has no such message.<para />
    /// retail: CM_Qualities::DispatchUI_UpdateSkillAC
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same skill.</param>
    public readonly record struct GameMessagePublicUpdateSkillAC(
        byte Sequence,
        uint ObjectId,
        Skill Skill,
        SkillAdvancementClass AdvancementClass) : IGameMessage<GameMessagePublicUpdateSkillAC>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdateSkillAC;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt32((uint)AdvancementClass);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdateSkillAC message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var skill = (Skill)reader.ReadUInt32();
            var advancementClass = (SkillAdvancementClass)reader.ReadUInt32();

            message = new GameMessagePublicUpdateSkillAC(sequence, objectId, skill, advancementClass);

            return !reader.Failed;
        }
    }
}
