using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A page of a book with its text: the answer to a request for it.
    /// </summary>
    /// <param name="Page">The number of the page, from zero.</param>
    public readonly record struct GameEventBookPageDataResponse(uint BookId, int Page, PageData Data) : IGameEvent<GameEventBookPageDataResponse>
    {
        public static GameEventType EventType => GameEventType.BookPageDataResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(Page);
            Data.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventBookPageDataResponse message)
        {
            var bookId = reader.ReadUInt32();
            var page = reader.ReadInt32();
            var data = PageData.Read(ref reader);

            message = new GameEventBookPageDataResponse(bookId, page, data);

            return !reader.Failed;
        }
    }
}
