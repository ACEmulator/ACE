namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One texture of one part of an object's model, replaced by another.<para />
    /// retail: TextureMapChange::Pack
    /// </summary>
    public readonly record struct TextureChange(byte PartIndex, uint OldTextureId, uint NewTextureId) : IMessageStructure<TextureChange>
    {
        // Textures are sent as their place among the dat files' textures
        private const uint TextureFirstId = 0x05000000;

        public static int MinSize => 5;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(PartIndex);
            writer.WritePackedDataId(OldTextureId, TextureFirstId);
            writer.WritePackedDataId(NewTextureId, TextureFirstId);
        }

        public static TextureChange Read(ref MessageReader reader)
        {
            var partIndex = reader.ReadByte();
            var oldTextureId = reader.ReadPackedDataId(TextureFirstId);
            var newTextureId = reader.ReadPackedDataId(TextureFirstId);

            return new TextureChange(partIndex, oldTextureId, newTextureId);
        }
    }
}
