namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Moves a piece in a game of chess.
    /// </summary>
    public readonly record struct GameActionChessMove(int FromX, int FromY, int ToX, int ToY) : IGameAction<GameActionChessMove>
    {
        public static GameActionType ActionType => GameActionType.ChessMove;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteInt32(FromX);
            writer.WriteInt32(FromY);
            writer.WriteInt32(ToX);
            writer.WriteInt32(ToY);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChessMove message)
        {
            var fromX = reader.ReadInt32();
            var fromY = reader.ReadInt32();
            var toX = reader.ReadInt32();
            var toY = reader.ReadInt32();

            message = new GameActionChessMove(fromX, fromY, toX, toY);

            return !reader.Failed;
        }
    }
}
