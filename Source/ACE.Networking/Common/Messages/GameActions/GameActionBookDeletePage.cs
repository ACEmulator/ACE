namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Deletes a page of a book.
    /// </summary>
    /// <param name="Page">The first page is 0.</param>
    public readonly record struct GameActionBookDeletePage(uint BookId, int Page) : IGameAction<GameActionBookDeletePage>
    {
        public static GameActionType ActionType => GameActionType.BookDeletePage;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(Page);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBookDeletePage message)
        {
            var bookId = reader.ReadUInt32();
            var page = reader.ReadInt32();

            message = new GameActionBookDeletePage(bookId, page);

            return !reader.Failed;
        }
    }
}
