using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: a property that is text has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePrivateUpdatePropertyString(
        byte Sequence,
        PropertyString Property,
        string Value) : IGameMessage<GameMessagePrivateUpdatePropertyString>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdatePropertyString;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
            writer.Align();
            writer.WriteString16(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdatePropertyString message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyString)reader.ReadUInt32();

            reader.Align();

            var value = reader.ReadString16();

            message = new GameMessagePrivateUpdatePropertyString(sequence, property, value);

            return !reader.Failed;
        }
    }
}
