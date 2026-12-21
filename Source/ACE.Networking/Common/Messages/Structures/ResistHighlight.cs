namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Which of the values that a weapon gives its wielder are changed by enchantments.
    /// </summary>
    /// <param name="Highlights">The values that an enchantment has changed, which the client shows in a color.</param>
    /// <param name="Colors">Of those, the ones that are changed for the better. The client shows them green and the others red.</param>
    public readonly record struct ResistHighlight(ResistMask Highlights, ResistMask Colors) : IMessageStructure<ResistHighlight>
    {
        public static int MinSize => 4;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16((ushort)Highlights);
            writer.WriteUInt16((ushort)Colors);
        }

        public static ResistHighlight Read(ref MessageReader reader)
        {
            var highlights = (ResistMask)reader.ReadUInt16();
            var colors = (ResistMask)reader.ReadUInt16();

            return new ResistHighlight(highlights, colors);
        }
    }
}
