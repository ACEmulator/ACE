using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: a property that is a 64-bit whole number has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePrivateUpdatePropertyInt64(
        byte Sequence,
        PropertyInt64 Property,
        long Value) : IGameMessage<GameMessagePrivateUpdatePropertyInt64>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdatePropertyInt64;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
            writer.WriteInt64(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdatePropertyInt64 message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyInt64)reader.ReadUInt32();
            var value = reader.ReadInt64();

            message = new GameMessagePrivateUpdatePropertyInt64(sequence, property, value);

            return !reader.Failed;
        }
    }
}
