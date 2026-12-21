namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the client's ping.
    /// </summary>
    public readonly record struct GameEventPingResponse : IGameEvent<GameEventPingResponse>
    {
        public static GameEventType EventType => GameEventType.PingResponse;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventPingResponse message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
