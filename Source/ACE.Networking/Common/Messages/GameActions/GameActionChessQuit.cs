namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Leaves the game of chess.
    /// </summary>
    public readonly record struct GameActionChessQuit : IGameAction<GameActionChessQuit>
    {
        public static GameActionType ActionType => GameActionType.ChessQuit;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChessQuit message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
