using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a property that is the id of a dat file has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePublicUpdatePropertyDataID(
        byte Sequence,
        uint ObjectId,
        PropertyDataId Property,
        uint Value) : IGameMessage<GameMessagePublicUpdatePropertyDataID>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdatePropertyDataID;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdatePropertyDataID message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var property = (PropertyDataId)reader.ReadUInt32();
            var value = reader.ReadUInt32();

            message = new GameMessagePublicUpdatePropertyDataID(sequence, objectId, property, value);

            return !reader.Failed;
        }
    }
}
