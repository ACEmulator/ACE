using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Something said on one of the game's own channels, such as the fellowship's or the allegiance's.<para />
    /// retail: CM_Communication::DispatchUI_ChannelBroadcast
    /// </summary>
    /// <param name="SenderName">Who said it. Servers leave it empty on the copy that they send back to the one who said it.</param>
    public readonly record struct GameEventChannelBroadcast(Channel Channel, string SenderName, string Text) : IGameEvent<GameEventChannelBroadcast>
    {
        public static GameEventType EventType => GameEventType.ChannelBroadcast;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Channel);
            writer.WriteString16(SenderName);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventChannelBroadcast message)
        {
            var channel = (Channel)reader.ReadUInt32();
            var senderName = reader.ReadString16();
            var text = reader.ReadString16();

            message = new GameEventChannelBroadcast(channel, senderName, text);

            return !reader.Failed;
        }
    }
}
