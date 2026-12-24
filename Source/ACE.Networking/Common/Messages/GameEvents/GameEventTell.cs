using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Something said to the player alone.<para />
    /// retail: CM_Communication::DispatchUI_HearDirectSpeech
    /// </summary>
    /// <param name="SenderId">The object that spoke.</param>
    /// <param name="TargetId">The object spoken to: the player.</param>
    /// <param name="Type">The kind of text, which the client colors and filters by.</param>
    /// <param name="SecretFlags">Zero from every server known.</param>
    public readonly record struct GameEventTell(
        string Text,
        string SenderName,
        uint SenderId,
        uint TargetId,
        ChatMessageType Type,
        uint SecretFlags) : IGameEvent<GameEventTell>
    {
        public static GameEventType EventType => GameEventType.Tell;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
            writer.WriteString16(SenderName);
            writer.WriteUInt32(SenderId);
            writer.WriteUInt32(TargetId);
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(SecretFlags);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventTell message)
        {
            var text = reader.ReadString16();
            var senderName = reader.ReadString16();
            var senderId = reader.ReadUInt32();
            var targetId = reader.ReadUInt32();
            var type = (ChatMessageType)reader.ReadUInt32();
            var secretFlags = reader.ReadUInt32();

            message = new GameEventTell(text, senderName, senderId, targetId, type, secretFlags);

            return !reader.Failed;
        }
    }
}
