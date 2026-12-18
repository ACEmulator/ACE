using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: an attribute as it is now.<para />
    /// retail: CM_Qualities::DispatchUI_UpdateAttribute
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same attribute.</param>
    /// <param name="Ranks">The levels bought with experience.</param>
    public readonly record struct GameMessagePublicUpdateAttribute(
        byte Sequence,
        uint ObjectId,
        PropertyAttribute Attribute,
        uint Ranks,
        uint StartingValue,
        uint ExperienceSpent) : IGameMessage<GameMessagePublicUpdateAttribute>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdateAttribute;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Attribute);
            writer.WriteUInt32(Ranks);
            writer.WriteUInt32(StartingValue);
            writer.WriteUInt32(ExperienceSpent);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdateAttribute message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var attribute = (PropertyAttribute)reader.ReadUInt32();
            var ranks = reader.ReadUInt32();
            var startingValue = reader.ReadUInt32();
            var experienceSpent = reader.ReadUInt32();

            message = new GameMessagePublicUpdateAttribute(sequence, objectId, attribute, ranks, startingValue, experienceSpent);

            return !reader.Failed;
        }
    }
}
