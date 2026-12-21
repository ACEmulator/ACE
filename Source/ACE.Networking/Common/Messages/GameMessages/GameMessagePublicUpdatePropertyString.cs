using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a property that is text has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePublicUpdatePropertyString(
        byte Sequence,
        PropertyString Property,
        uint ObjectId,
        string Value) : IGameMessage<GameMessagePublicUpdatePropertyString>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdatePropertyString;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32(ObjectId);
            writer.Align();
            writer.WriteString16(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdatePropertyString message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyString)reader.ReadUInt32();
            var objectId = reader.ReadUInt32();

            reader.Align();

            var value = reader.ReadString16();

            message = new GameMessagePublicUpdatePropertyString(sequence, property, objectId, value);

            return !reader.Failed;
        }
    }
}
