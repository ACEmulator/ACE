namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A page of a book: who wrote it, and its text when that is sent with it.<para />
    /// retail: PageData::Pack, PageData::UnPack
    /// </summary>
    /// <param name="AuthorAccount">The account of the author, which a server has no reason to tell a player.</param>
    /// <param name="IgnoreAuthor">Whether the client is to show the page without its author.</param>
    /// <param name="Text">Null when the text is not sent, as in the list of the pages of a book.</param>
    public readonly record struct PageData(uint AuthorId, string AuthorName, string AuthorAccount, bool IgnoreAuthor, string Text) : IMessageStructure<PageData>
    {
        // Marks the layout of the end, in which the two flags follow. Without it the client reads an older layout, which is refused here.
        private const uint Layout = 0xFFFF0002;

        public static int MinSize => 20;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(AuthorId);
            writer.WriteString16(AuthorName);
            writer.WriteString16(AuthorAccount);
            writer.WriteUInt32(Layout);
            writer.WriteUInt32((uint)(Text != null ? 1 : 0));
            writer.WriteUInt32((uint)(IgnoreAuthor ? 1 : 0));

            if (Text != null)
                writer.WriteString16(Text);
        }

        public static PageData Read(ref MessageReader reader)
        {
            var authorId = reader.ReadUInt32();
            var authorName = reader.ReadString16();
            var authorAccount = reader.ReadString16();

            if (reader.ReadUInt32() != Layout)
                reader.Fail();

            var textIncluded = reader.ReadUInt32() != 0;
            var ignoreAuthor = reader.ReadUInt32() != 0;
            var text = textIncluded ? reader.ReadString16() : null;

            return new PageData(authorId, authorName, authorAccount, ignoreAuthor, text);
        }
    }
}
