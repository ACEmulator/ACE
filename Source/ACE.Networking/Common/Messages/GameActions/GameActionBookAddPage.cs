namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Adds a page to a book.
    /// </summary>
    public readonly record struct GameActionBookAddPage(uint BookId) : IGameAction<GameActionBookAddPage>
    {
        public static GameActionType ActionType => GameActionType.BookAddPage;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBookAddPage message)
        {
            var bookId = reader.ReadUInt32();

            message = new GameActionBookAddPage(bookId);

            return !reader.Failed;
        }
    }
}
