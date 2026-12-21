namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A game of chess is over.
    /// </summary>
    /// <param name="Winner">The team that won.</param>
    public readonly record struct GameEventGameOver(uint BoardId, int Winner) : IGameEvent<GameEventGameOver>
    {
        public static GameEventType EventType => GameEventType.GameOver;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BoardId);
            writer.WriteInt32(Winner);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventGameOver message)
        {
            var boardId = reader.ReadUInt32();
            var winner = reader.ReadInt32();

            message = new GameEventGameOver(boardId, winner);

            return !reader.Failed;
        }
    }
}
