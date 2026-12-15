namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One part of an object's model, replaced by another.<para />
    /// retail: AnimPartChange::Pack
    /// </summary>
    public readonly record struct AnimPartChange(byte PartIndex, uint PartId) : IMessageStructure<AnimPartChange>
    {
        // Parts are sent as their place among the dat files' parts
        private const uint PartFirstId = 0x01000000;

        public static int MinSize => 3;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(PartIndex);
            writer.WritePackedDataId(PartId, PartFirstId);
        }

        public static AnimPartChange Read(ref MessageReader reader)
        {
            var partIndex = reader.ReadByte();
            var partId = reader.ReadPackedDataId(PartFirstId);

            return new AnimPartChange(partIndex, partId);
        }
    }
}
