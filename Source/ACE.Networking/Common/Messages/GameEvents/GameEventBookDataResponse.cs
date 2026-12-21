using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A book, without the text of its pages: the answer to the use of it.
    /// </summary>
    /// <param name="MaxPages">The most pages that the book can have.</param>
    /// <param name="MaxPagesOfList">The same number again, as part of the list of pages. Retail servers sent the two alike.</param>
    /// <param name="ScribeId">The character that inscribed the book, or zero.</param>
    public readonly record struct GameEventBookDataResponse(
        uint BookId,
        int MaxPages,
        int MaxPagesOfList,
        int MaxCharactersPerPage,
        IReadOnlyList<PageData> Pages,
        string Inscription,
        uint ScribeId,
        string ScribeName) : IGameEvent<GameEventBookDataResponse>
    {
        public static GameEventType EventType => GameEventType.BookDataResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BookId);
            writer.WriteInt32(MaxPages);
            writer.WriteInt32(MaxPagesOfList);
            writer.WriteInt32(MaxCharactersPerPage);
            writer.WriteList(Pages);
            writer.WriteString16(Inscription);
            writer.WriteUInt32(ScribeId);
            writer.WriteString16(ScribeName);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventBookDataResponse message)
        {
            var bookId = reader.ReadUInt32();
            var maxPages = reader.ReadInt32();
            var maxPagesOfList = reader.ReadInt32();
            var maxCharactersPerPage = reader.ReadInt32();
            var pages = reader.ReadList<PageData>();
            var inscription = reader.ReadString16();
            var scribeId = reader.ReadUInt32();
            var scribeName = reader.ReadString16();

            message = new GameEventBookDataResponse(bookId, maxPages, maxPagesOfList, maxCharactersPerPage, pages, inscription, scribeId, scribeName);

            return !reader.Failed;
        }
    }
}
