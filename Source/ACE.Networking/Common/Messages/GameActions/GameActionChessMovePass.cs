namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Passes the turn in the game of chess.
    /// </summary>
    public readonly record struct GameActionChessMovePass : IGameAction<GameActionChessMovePass>
    {
        public static GameActionType ActionType => GameActionType.ChessMovePass;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChessMovePass message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
