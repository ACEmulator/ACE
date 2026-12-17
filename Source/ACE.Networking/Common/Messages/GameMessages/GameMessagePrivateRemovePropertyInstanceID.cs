using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: a property that is the id of an object has no value any more.<para />
    /// Retail servers sent it. Today's ACE.Server has no such message.<para />
    /// retail: CM_Qualities::DispatchUI_PrivateRemoveInstanceIDEvent
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same property.</param>
    public readonly record struct GameMessagePrivateRemovePropertyInstanceID(
        byte Sequence,
        PropertyInstanceId Property) : IGameMessage<GameMessagePrivateRemovePropertyInstanceID>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateRemovePropertyInstanceID;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Property);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateRemovePropertyInstanceID message)
        {
            var sequence = reader.ReadByte();
            var property = (PropertyInstanceId)reader.ReadUInt32();

            message = new GameMessagePrivateRemovePropertyInstanceID(sequence, property);

            return !reader.Failed;
        }
    }
}
