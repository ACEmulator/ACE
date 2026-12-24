namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// One side of a trade has cleared what it offered.
    /// </summary>
    /// <param name="WhoId">The player who cleared it.</param>
    public readonly record struct GameEventResetTrade(uint WhoId) : IGameEvent<GameEventResetTrade>
    {
        public static GameEventType EventType => GameEventType.ResetTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(WhoId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventResetTrade message)
        {
            var whoId = reader.ReadUInt32();

            message = new GameEventResetTrade(whoId);

            return !reader.Failed;
        }
    }
}
