using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A game of chess starts.
    /// </summary>
    /// <param name="Color">The team that moves first.</param>
    public readonly record struct GameEventStartGame(uint BoardId, ChessColor Color) : IGameEvent<GameEventStartGame>
    {
        public static GameEventType EventType => GameEventType.StartGame;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BoardId);
            writer.WriteInt32((int)Color);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventStartGame message)
        {
            var boardId = reader.ReadUInt32();
            var color = (ChessColor)reader.ReadInt32();

            message = new GameEventStartGame(boardId, color);

            return !reader.Failed;
        }
    }
}
