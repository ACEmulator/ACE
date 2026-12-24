namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Which of a piece of armor's values are changed by enchantments.
    /// </summary>
    /// <param name="Highlights">The values that an enchantment has changed, which the client shows in a color.</param>
    /// <param name="Colors">Of those, the ones that are changed for the better. The client shows them green and the others red.</param>
    public readonly record struct ArmorHighlight(ArmorMask Highlights, ArmorMask Colors) : IMessageStructure<ArmorHighlight>
    {
        public static int MinSize => 4;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16((ushort)Highlights);
            writer.WriteUInt16((ushort)Colors);
        }

        public static ArmorHighlight Read(ref MessageReader reader)
        {
            var highlights = (ArmorMask)reader.ReadUInt16();
            var colors = (ArmorMask)reader.ReadUInt16();

            return new ArmorHighlight(highlights, colors);
        }
    }
}
