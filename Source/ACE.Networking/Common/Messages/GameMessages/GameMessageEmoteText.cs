namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An emote that the player can see: text that follows the sender's name, as in "Name waves."<para />
    /// retail: CM_Communication::DispatchUI_HearEmote
    /// </summary>
    public readonly record struct GameMessageEmoteText(uint SenderId, string SenderName, string Text) : IGameMessage<GameMessageEmoteText>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.EmoteText;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SenderId);
            writer.WriteString16(SenderName);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageEmoteText message)
        {
            var senderId = reader.ReadUInt32();
            var senderName = reader.ReadString16();
            var text = reader.ReadString16();

            message = new GameMessageEmoteText(senderId, senderName, text);

            return !reader.Failed;
        }
    }
}
