namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request to add a page to a book.
    /// </summary>
    /// <param name="Page">The first page is 0.</param>
    public readonly record struct GameEventBookAddPageResponse(uint BookId, int Page, bool Success) : IGameEvent<GameEventBookAddPageResponse>
    {
        public static GameEventType EventType => GameEventType.BookAddPageResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(Page);
            writer.WriteUInt32((uint)(Success ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventBookAddPageResponse message)
        {
            var bookId = reader.ReadUInt32();
            var page = reader.ReadInt32();
            var success = reader.ReadUInt32() != 0;

            message = new GameEventBookAddPageResponse(bookId, page, success);

            return !reader.Failed;
        }
    }
}
