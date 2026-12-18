namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Neither side of the trade has accepted it any longer: what is offered has changed.
    /// </summary>
    public readonly record struct GameEventClearTradeAcceptance : IGameEvent<GameEventClearTradeAcceptance>
    {
        public static GameEventType EventType => GameEventType.ClearTradeAcceptance;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventClearTradeAcceptance message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
