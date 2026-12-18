namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Joins a game of chess.
    /// </summary>
    public readonly record struct GameActionChessJoin(uint BoardId, int Team) : IGameAction<GameActionChessJoin>
    {
        public static GameActionType ActionType => GameActionType.ChessJoin;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BoardId);
            writer.WriteInt32(Team);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChessJoin message)
        {
            var boardId = reader.ReadUInt32();
            var team = reader.ReadInt32();

            message = new GameActionChessJoin(boardId, team);

            return !reader.Failed;
        }
    }
}
