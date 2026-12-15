using System;
using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// How an object's look differs from its model as the dat files have it: the clothes and the colors of a character, for one.<para />
    /// retail: ObjDesc::Pack, ObjDesc::UnPack
    /// </summary>
    /// <param name="PaletteId">The palette that the sub-palettes are put into. It is sent only when there are sub-palettes.</param>
    public readonly record struct ObjectAppearance(
        uint PaletteId,
        IReadOnlyList<SubPaletteChange> SubPalettes,
        IReadOnlyList<TextureChange> TextureChanges,
        IReadOnlyList<AnimPartChange> AnimPartChanges) : IMessageStructure<ObjectAppearance>
    {
        /// <summary>
        /// The most changes of a kind, which are counted in a byte.
        /// </summary>
        public const int MaxChanges = 255;

        private const byte Version = 0x11;

        public static int MinSize => 4;

        /// <summary>
        /// Writes the appearance, and the padding after it.
        /// </summary>
        /// <exception cref="ArgumentException">There are more than 255 changes of a kind.</exception>
        public void Write(ref MessageWriter writer)
        {
            var subPalettes = SubPalettes?.Count ?? 0;
            var textureChanges = TextureChanges?.Count ?? 0;
            var animPartChanges = AnimPartChanges?.Count ?? 0;

            if (subPalettes > MaxChanges || textureChanges > MaxChanges || animPartChanges > MaxChanges)
                throw new ArgumentException($"An appearance can have at most {MaxChanges} changes of a kind.");

            writer.WriteByte(Version);
            writer.WriteByte((byte)subPalettes);
            writer.WriteByte((byte)textureChanges);
            writer.WriteByte((byte)animPartChanges);

            if (subPalettes > 0)
                writer.WritePackedDataId(PaletteId, SubPaletteChange.PaletteFirstId);

            for (var i = 0; i < subPalettes; i++)
                SubPalettes[i].Write(ref writer);

            for (var i = 0; i < textureChanges; i++)
                TextureChanges[i].Write(ref writer);

            for (var i = 0; i < animPartChanges; i++)
                AnimPartChanges[i].Write(ref writer);

            writer.Align();
        }

        public static ObjectAppearance Read(ref MessageReader reader)
        {
            if (reader.ReadByte() != Version)
                reader.Fail();

            var subPalettes = Allocate<SubPaletteChange>(ref reader, reader.ReadByte());
            var textureChanges = Allocate<TextureChange>(ref reader, reader.ReadByte());
            var animPartChanges = Allocate<AnimPartChange>(ref reader, reader.ReadByte());

            var paletteId = subPalettes.Length > 0 ? reader.ReadPackedDataId(SubPaletteChange.PaletteFirstId) : 0;

            for (var i = 0; i < subPalettes.Length; i++)
                subPalettes[i] = SubPaletteChange.Read(ref reader);

            for (var i = 0; i < textureChanges.Length; i++)
                textureChanges[i] = TextureChange.Read(ref reader);

            for (var i = 0; i < animPartChanges.Length; i++)
                animPartChanges[i] = AnimPartChange.Read(ref reader);

            reader.Align();

            return new ObjectAppearance(paletteId, subPalettes, textureChanges, animPartChanges);
        }

        private static T[] Allocate<T>(ref MessageReader reader, byte count) where T : IMessageStructure<T>
        {
            var checkedCount = reader.CheckCount(count, T.MinSize);

            return checkedCount == 0 ? Array.Empty<T>() : new T[checkedCount];
        }
    }
}
