namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// One side of a trade has declined it.
    /// </summary>
    /// <param name="WhoId">The player who declined.</param>
    public readonly record struct GameEventDeclineTrade(uint WhoId) : IGameEvent<GameEventDeclineTrade>
    {
        public static GameEventType EventType => GameEventType.DeclineTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(WhoId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventDeclineTrade message)
        {
            var whoId = reader.ReadUInt32();

            message = new GameEventDeclineTrade(whoId);

            return !reader.Failed;
        }
    }
}
