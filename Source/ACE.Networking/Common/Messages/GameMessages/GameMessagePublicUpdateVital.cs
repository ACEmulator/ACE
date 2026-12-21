using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a vital as it is now: health, stamina or mana.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same vital.</param>
    /// <param name="Ranks">The levels bought with experience.</param>
    public readonly record struct GameMessagePublicUpdateVital(
        byte Sequence,
        uint ObjectId,
        PropertyAttribute2nd Vital,
        uint Ranks,
        uint StartingValue,
        uint ExperienceSpent,
        uint Current) : IGameMessage<GameMessagePublicUpdateVital>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdateVital;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Vital);
            writer.WriteUInt32(Ranks);
            writer.WriteUInt32(StartingValue);
            writer.WriteUInt32(ExperienceSpent);
            writer.WriteUInt32(Current);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdateVital message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var vital = (PropertyAttribute2nd)reader.ReadUInt32();
            var ranks = reader.ReadUInt32();
            var startingValue = reader.ReadUInt32();
            var experienceSpent = reader.ReadUInt32();
            var current = reader.ReadUInt32();

            message = new GameMessagePublicUpdateVital(sequence, objectId, vital, ranks, startingValue, experienceSpent, current);

            return !reader.Failed;
        }
    }
}
