using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The characters that listen to a chat channel: the answer to a request for them.
    /// </summary>
    public readonly record struct GameEventChannelList(IReadOnlyList<string> Names) : IGameEvent<GameEventChannelList>
    {
        public static GameEventType EventType => GameEventType.ChannelList;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16List(Names);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventChannelList message)
        {
            var names = reader.ReadString16List();

            message = new GameEventChannelList(names);

            return !reader.Failed;
        }
    }
}
