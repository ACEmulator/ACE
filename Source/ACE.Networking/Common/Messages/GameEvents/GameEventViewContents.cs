using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What a container holds, sent when the player opens it.
    /// </summary>
    public readonly record struct GameEventViewContents(uint ContainerId, IReadOnlyList<ContentProfile> Contents) : IGameEvent<GameEventViewContents>
    {
        public static GameEventType EventType => GameEventType.ViewContents;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ContainerId);
            writer.WriteList(Contents);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventViewContents message)
        {
            var containerId = reader.ReadUInt32();
            var contents = reader.ReadList<ContentProfile>();

            message = new GameEventViewContents(containerId, contents);

            return !reader.Failed;
        }
    }
}
