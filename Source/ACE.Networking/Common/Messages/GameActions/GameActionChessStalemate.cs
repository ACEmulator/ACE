namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Offers a stalemate in the game of chess, or takes the offer back.
    /// </summary>
    public readonly record struct GameActionChessStalemate(bool Offered) : IGameAction<GameActionChessStalemate>
    {
        public static GameActionType ActionType => GameActionType.ChessStalemate;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Offered ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChessStalemate message)
        {
            var offered = reader.ReadUInt32() != 0;

            message = new GameActionChessStalemate(offered);

            return !reader.Failed;
        }
    }
}
