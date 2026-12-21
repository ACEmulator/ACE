using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: a property that is a yes or no has a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePrivateUpdatePropertyBool(
        byte Sequence,
        PropertyBool Property,
        bool Value) : IGameMessage<GameMessagePrivateUpdatePropertyBool>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdatePropertyBool;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
            writer.WriteUInt32((uint)(Value ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdatePropertyBool message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyBool)reader.ReadUInt32();
            var value = reader.ReadUInt32() != 0;

            message = new GameMessagePrivateUpdatePropertyBool(sequence, property, value);

            return !reader.Failed;
        }
    }
}
