using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a property that is a 64-bit whole number has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePublicUpdatePropertyInt64(
        byte Sequence,
        uint ObjectId,
        PropertyInt64 Property,
        long Value) : IGameMessage<GameMessagePublicUpdatePropertyInt64>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdatePropertyInt64;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Property);
            writer.WriteInt64(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdatePropertyInt64 message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var property = (PropertyInt64)reader.ReadUInt32();
            var value = reader.ReadInt64();

            message = new GameMessagePublicUpdatePropertyInt64(sequence, objectId, property, value);

            return !reader.Failed;
        }
    }
}
