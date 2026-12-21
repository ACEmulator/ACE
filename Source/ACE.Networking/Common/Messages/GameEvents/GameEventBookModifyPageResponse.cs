namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request to change a page of a book.
    /// </summary>
    /// <param name="Page">The first page is 0.</param>
    public readonly record struct GameEventBookModifyPageResponse(uint BookId, int Page, bool Success) : IGameEvent<GameEventBookModifyPageResponse>
    {
        public static GameEventType EventType => GameEventType.BookModifyPageResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(Page);
            writer.WriteUInt32((uint)(Success ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventBookModifyPageResponse message)
        {
            var bookId = reader.ReadUInt32();
            var page = reader.ReadInt32();
            var success = reader.ReadUInt32() != 0;

            message = new GameEventBookModifyPageResponse(bookId, page, success);

            return !reader.Failed;
        }
    }
}
