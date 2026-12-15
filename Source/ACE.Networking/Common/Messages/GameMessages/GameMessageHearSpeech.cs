using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Something said aloud where the player can hear it.<para />
    /// retail: CM_Communication::DispatchUI_HearSpeech
    /// </summary>
    /// <param name="SenderId">The object that spoke.</param>
    /// <param name="Type">The kind of text, which the client colors and filters by.</param>
    public readonly record struct GameMessageHearSpeech(string Text, string SenderName, uint SenderId, ChatMessageType Type) : IGameMessage<GameMessageHearSpeech>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.HearSpeech;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
            writer.WriteString16(SenderName);
            writer.WriteUInt32(SenderId);
            writer.WriteUInt32((uint)Type);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageHearSpeech message)
        {
            var text = reader.ReadString16();
            var senderName = reader.ReadString16();
            var senderId = reader.ReadUInt32();
            var type = (ChatMessageType)reader.ReadUInt32();

            message = new GameMessageHearSpeech(text, senderName, senderId, type);

            return !reader.Failed;
        }
    }
}
