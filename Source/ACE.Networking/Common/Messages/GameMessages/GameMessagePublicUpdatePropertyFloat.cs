using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a property that is a number has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePublicUpdatePropertyFloat(
        byte Sequence,
        uint ObjectId,
        PropertyFloat Property,
        double Value) : IGameMessage<GameMessagePublicUpdatePropertyFloat>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdatePropertyFloat;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Property);
            writer.WriteDouble(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdatePropertyFloat message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var property = (PropertyFloat)reader.ReadUInt32();
            var value = reader.ReadDouble();

            message = new GameMessagePublicUpdatePropertyFloat(sequence, objectId, property, value);

            return !reader.Failed;
        }
    }
}
