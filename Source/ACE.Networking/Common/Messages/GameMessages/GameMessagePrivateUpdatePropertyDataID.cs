using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: a property that is the id of a dat file has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePrivateUpdatePropertyDataID(
        byte Sequence,
        PropertyDataId Property,
        uint Value) : IGameMessage<GameMessagePrivateUpdatePropertyDataID>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdatePropertyDataID;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdatePropertyDataID message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyDataId)reader.ReadUInt32();
            var value = reader.ReadUInt32();

            message = new GameMessagePrivateUpdatePropertyDataID(sequence, property, value);

            return !reader.Failed;
        }
    }
}
