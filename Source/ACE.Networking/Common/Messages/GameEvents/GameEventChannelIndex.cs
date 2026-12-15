using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The chat channels that the player's character may use.
    /// </summary>
    public readonly record struct GameEventChannelIndex(IReadOnlyList<string> Channels) : IGameEvent<GameEventChannelIndex>
    {
        public static GameEventType EventType => GameEventType.ChannelIndex;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16List(Channels);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventChannelIndex message)
        {
            var channels = reader.ReadString16List();

            message = new GameEventChannelIndex(channels);

            return !reader.Failed;
        }
    }
}
