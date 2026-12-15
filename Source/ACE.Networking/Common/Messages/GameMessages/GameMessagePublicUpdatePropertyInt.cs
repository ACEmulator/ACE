using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a property that is a whole number has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePublicUpdatePropertyInt(
        byte Sequence,
        uint ObjectId,
        PropertyInt Property,
        int Value) : IGameMessage<GameMessagePublicUpdatePropertyInt>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdatePropertyInt;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Property);
            writer.WriteInt32(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdatePropertyInt message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var property = (PropertyInt)reader.ReadUInt32();
            var value = reader.ReadInt32();

            message = new GameMessagePublicUpdatePropertyInt(sequence, objectId, property, value);

            return !reader.Failed;
        }
    }
}
