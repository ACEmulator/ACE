namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An emote that the player can see, which the sender's character also acts out.<para />
    /// retail: CM_Communication::DispatchUI_HearSoulEmote
    /// </summary>
    public readonly record struct GameMessageSoulEmote(uint SenderId, string SenderName, string Text) : IGameMessage<GameMessageSoulEmote>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.SoulEmote;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SenderId);
            writer.WriteString16(SenderName);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageSoulEmote message)
        {
            var senderId = reader.ReadUInt32();
            var senderName = reader.ReadString16();
            var text = reader.ReadString16();

            message = new GameMessageSoulEmote(senderId, senderName, text);

            return !reader.Failed;
        }
    }
}
