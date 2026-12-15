namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A member of an allegiance, and the member above it in the tree that the client draws.
    /// </summary>
    /// <param name="TreeParentId">The member above this one.</param>
    public readonly record struct AllegianceRecord(uint TreeParentId, AllegianceData Data) : IMessageStructure<AllegianceRecord>
    {
        public static int MinSize => 40;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TreeParentId);
            Data.Write(ref writer);
        }

        public static AllegianceRecord Read(ref MessageReader reader)
        {
            var treeParentId = reader.ReadUInt32();
            var data = AllegianceData.Read(ref reader);

            return new AllegianceRecord(treeParentId, data);
        }
    }
}
