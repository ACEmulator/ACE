using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: a property that is a yes or no has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePublicUpdatePropertyBool(
        byte Sequence,
        uint ObjectId,
        PropertyBool Property,
        bool Value) : IGameMessage<GameMessagePublicUpdatePropertyBool>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdatePropertyBool;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32((uint)(Value ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdatePropertyBool message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var property = (PropertyBool)reader.ReadUInt32();
            var value = reader.ReadUInt32() != 0;

            message = new GameMessagePublicUpdatePropertyBool(sequence, objectId, property, value);

            return !reader.Failed;
        }
    }
}
