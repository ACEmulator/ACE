using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Something said aloud where the player can hear it, with how far it carries.<para />
    /// retail: CM_Communication::DispatchUI_HearRangedSpeech
    /// </summary>
    /// <param name="SenderId">The object that spoke.</param>
    /// <param name="Range">How far the speech carries, in metres.</param>
    /// <param name="Type">The kind of text, which the client colors and filters by.</param>
    public readonly record struct GameMessageHearRangedSpeech(
        string Text,
        string SenderName,
        uint SenderId,
        float Range,
        ChatMessageType Type) : IGameMessage<GameMessageHearRangedSpeech>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.HearRangedSpeech;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
            writer.WriteString16(SenderName);
            writer.WriteUInt32(SenderId);
            writer.WriteSingle(Range);
            writer.WriteUInt32((uint)Type);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageHearRangedSpeech message)
        {
            var text = reader.ReadString16();
            var senderName = reader.ReadString16();
            var senderId = reader.ReadUInt32();
            var range = reader.ReadSingle();
            var type = (ChatMessageType)reader.ReadUInt32();

            message = new GameMessageHearRangedSpeech(text, senderName, senderId, range, type);

            return !reader.Failed;
        }
    }
}
