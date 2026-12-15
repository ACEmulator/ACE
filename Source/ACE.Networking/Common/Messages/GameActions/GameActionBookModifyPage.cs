namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Writes a page of a book.
    /// </summary>
    /// <param name="Page">The first page is 0.</param>
    public readonly record struct GameActionBookModifyPage(uint BookId, int Page, string Text) : IGameAction<GameActionBookModifyPage>
    {
        public static GameActionType ActionType => GameActionType.BookModifyPage;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(Page);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBookModifyPage message)
        {
            var bookId = reader.ReadUInt32();
            var page = reader.ReadInt32();
            var text = reader.ReadString16();

            message = new GameActionBookModifyPage(bookId, page, text);

            return !reader.Failed;
        }
    }
}
