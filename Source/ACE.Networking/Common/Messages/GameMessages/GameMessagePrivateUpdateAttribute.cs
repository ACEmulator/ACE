using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: an attribute as it is now.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same attribute.</param>
    /// <param name="Ranks">The levels bought with experience.</param>
    public readonly record struct GameMessagePrivateUpdateAttribute(
        byte Sequence,
        PropertyAttribute Attribute,
        uint Ranks,
        uint StartingValue,
        uint ExperienceSpent) : IGameMessage<GameMessagePrivateUpdateAttribute>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdateAttribute;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Attribute);
            writer.WriteUInt32(Ranks);
            writer.WriteUInt32(StartingValue);
            writer.WriteUInt32(ExperienceSpent);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdateAttribute message)
        {
            var sequence = reader.ReadByte();
            var attribute = (PropertyAttribute)reader.ReadUInt32();
            var ranks = reader.ReadUInt32();
            var startingValue = reader.ReadUInt32();
            var experienceSpent = reader.ReadUInt32();

            message = new GameMessagePrivateUpdateAttribute(sequence, attribute, ranks, startingValue, experienceSpent);

            return !reader.Failed;
        }
    }
}
