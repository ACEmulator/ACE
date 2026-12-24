namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player's fellowship is no more.
    /// </summary>
    public readonly record struct GameEventFellowshipDisband : IGameEvent<GameEventFellowshipDisband>
    {
        public static GameEventType EventType => GameEventType.FellowshipDisband;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFellowshipDisband message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
