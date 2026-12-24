namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for a page of a book.
    /// </summary>
    /// <param name="Page">The first page is 0.</param>
    public readonly record struct GameActionBookPageData(uint BookId, int Page) : IGameAction<GameActionBookPageData>
    {
        public static GameActionType ActionType => GameActionType.BookPageData;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(Page);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBookPageData message)
        {
            var bookId = reader.ReadUInt32();
            var page = reader.ReadInt32();

            message = new GameActionBookPageData(bookId, page);

            return !reader.Failed;
        }
    }
}
