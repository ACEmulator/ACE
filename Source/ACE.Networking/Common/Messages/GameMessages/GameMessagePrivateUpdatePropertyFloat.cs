using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: a property that is a number has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePrivateUpdatePropertyFloat(
        byte Sequence,
        PropertyFloat Property,
        double Value) : IGameMessage<GameMessagePrivateUpdatePropertyFloat>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdatePropertyFloat;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
            writer.WriteDouble(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdatePropertyFloat message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyFloat)reader.ReadUInt32();
            var value = reader.ReadDouble();

            message = new GameMessagePrivateUpdatePropertyFloat(sequence, property, value);

            return !reader.Failed;
        }
    }
}
