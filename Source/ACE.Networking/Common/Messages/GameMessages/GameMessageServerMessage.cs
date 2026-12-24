using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// A line of text for the chat window: the result of a spell, a combat line, a broadcast and so on.<para />
    /// retail: CM_Communication::DispatchUI_TextboxString
    /// </summary>
    /// <param name="Type">The kind of text, which the client colors and filters by.</param>
    public readonly record struct GameMessageServerMessage(string Text, ChatMessageType Type) : IGameMessage<GameMessageServerMessage>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.ServerMessage;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
            writer.WriteUInt32((uint)Type);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageServerMessage message)
        {
            var text = reader.ReadString16();
            var type = (ChatMessageType)reader.ReadUInt32();

            message = new GameMessageServerMessage(text, type);

            return !reader.Failed;
        }
    }
}
