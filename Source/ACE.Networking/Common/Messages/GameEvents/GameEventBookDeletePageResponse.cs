namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request to delete a page of a book.
    /// </summary>
    /// <param name="Page">The first page is 0.</param>
    public readonly record struct GameEventBookDeletePageResponse(uint BookId, int Page, bool Success) : IGameEvent<GameEventBookDeletePageResponse>
    {
        public static GameEventType EventType => GameEventType.BookDeletePageResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(Page);
            writer.WriteUInt32((uint)(Success ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventBookDeletePageResponse message)
        {
            var bookId = reader.ReadUInt32();
            var page = reader.ReadInt32();
            var success = reader.ReadUInt32() != 0;

            message = new GameEventBookDeletePageResponse(bookId, page, success);

            return !reader.Failed;
        }
    }
}
