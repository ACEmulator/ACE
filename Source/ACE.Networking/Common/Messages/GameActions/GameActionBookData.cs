namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for a book: its pages without their text.
    /// </summary>
    public readonly record struct GameActionBookData(uint BookId) : IGameAction<GameActionBookData>
    {
        public static GameActionType ActionType => GameActionType.BookData;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBookData message)
        {
            var bookId = reader.ReadUInt32();

            message = new GameActionBookData(bookId);

            return !reader.Failed;
        }
    }
}
