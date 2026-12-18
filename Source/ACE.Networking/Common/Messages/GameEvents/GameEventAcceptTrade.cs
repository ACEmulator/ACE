namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// One side of a trade has accepted it.
    /// </summary>
    /// <param name="WhoId">The player who accepted.</param>
    public readonly record struct GameEventAcceptTrade(uint WhoId) : IGameEvent<GameEventAcceptTrade>
    {
        public static GameEventType EventType => GameEventType.AcceptTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(WhoId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAcceptTrade message)
        {
            var whoId = reader.ReadUInt32();

            message = new GameEventAcceptTrade(whoId);

            return !reader.Failed;
        }
    }
}
