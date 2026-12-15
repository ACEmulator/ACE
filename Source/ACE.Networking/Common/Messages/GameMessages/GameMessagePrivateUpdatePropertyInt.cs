using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: a property that is a whole number has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePrivateUpdatePropertyInt(byte Sequence, PropertyInt Property, int Value) : IGameMessage<GameMessagePrivateUpdatePropertyInt>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdatePropertyInt;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
            writer.WriteInt32(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdatePropertyInt message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyInt)reader.ReadUInt32();
            var value = reader.ReadInt32();

            message = new GameMessagePrivateUpdatePropertyInt(sequence, property, value);

            return !reader.Failed;
        }
    }
}
