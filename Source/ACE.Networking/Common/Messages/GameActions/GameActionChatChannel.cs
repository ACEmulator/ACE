using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Says something on one of the game's own channels.<para />
    /// retail: CM_Communication::Event_ChannelBroadcast
    /// </summary>
    public readonly record struct GameActionChatChannel(Channel Channel, string Text) : IGameAction<GameActionChatChannel>
    {
        public static GameActionType ActionType => GameActionType.ChatChannel;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Channel);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChatChannel message)
        {
            var channel = (Channel)reader.ReadUInt32();
            var text = reader.ReadString16();

            message = new GameActionChatChannel(channel, text);

            return !reader.Failed;
        }
    }
}
