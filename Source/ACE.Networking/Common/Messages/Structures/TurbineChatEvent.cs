using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Something said in a chat room, as the others in the room are told.
    /// </summary>
    /// <param name="RoomId">The room, by the id that the list of the character's rooms gave for it.</param>
    /// <param name="SenderName">Who said it.</param>
    /// <param name="SenderId">The character that said it.</param>
    /// <param name="ChatType">The kind of room.</param>
    public readonly record struct TurbineChatEvent(uint RoomId, string SenderName, string Text, uint SenderId, int Result, ChatType ChatType)
        : IMessageStructure<TurbineChatEvent>
    {
        /// <summary>
        /// The size of what follows the text: the sender, a result and the kind of room.
        /// </summary>
        internal const uint ExtraDataSize = 12;

        public static int MinSize => 22;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(RoomId);
            writer.WriteWideString(SenderName);
            writer.WriteWideString(Text);
            writer.WriteUInt32(ExtraDataSize);
            writer.WriteUInt32(SenderId);
            writer.WriteInt32(Result);
            writer.WriteUInt32((uint)ChatType);
        }

        public static TurbineChatEvent Read(ref MessageReader reader)
        {
            var roomId = reader.ReadUInt32();
            var senderName = reader.ReadWideString();
            var text = reader.ReadWideString();

            if (reader.ReadUInt32() != ExtraDataSize)
                reader.Fail();

            var senderId = reader.ReadUInt32();
            var result = reader.ReadInt32();
            var chatType = (ChatType)reader.ReadUInt32();

            return new TurbineChatEvent(roomId, senderName, text, senderId, result, chatType);
        }
    }
}
