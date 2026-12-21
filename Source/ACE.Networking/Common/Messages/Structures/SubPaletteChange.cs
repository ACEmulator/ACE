namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A run of colors in an object's palette that is taken from another palette.<para />
    /// retail: Subpalette::Pack
    /// </summary>
    /// <param name="Offset">The first color that is replaced, counted in eights.</param>
    /// <param name="Length">How many colors are replaced, counted in eights. Zero is the whole palette.</param>
    public readonly record struct SubPaletteChange(uint PaletteId, byte Offset, byte Length) : IMessageStructure<SubPaletteChange>
    {
        // Palettes are sent as their place among the dat files' palettes
        internal const uint PaletteFirstId = 0x04000000;

        public static int MinSize => 4;

        /// <summary>
        /// The first color that is replaced.
        /// </summary>
        public int FirstColor => Offset * 8;

        /// <summary>
        /// How many colors are replaced.
        /// </summary>
        public int ColorCount => (Length == 0 ? 256 : Length) * 8;

        public void Write(ref MessageWriter writer)
        {
            writer.WritePackedDataId(PaletteId, PaletteFirstId);
            writer.WriteByte(Offset);
            writer.WriteByte(Length);
        }

        public static SubPaletteChange Read(ref MessageReader reader)
        {
            var paletteId = reader.ReadPackedDataId(PaletteFirstId);
            var offset = reader.ReadByte();
            var length = reader.ReadByte();

            return new SubPaletteChange(paletteId, offset, length);
        }
    }
}
