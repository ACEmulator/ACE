namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// An allegiance as one of its members sees it, with its size.<para />
    /// retail: AllegianceProfile::Pack
    /// </summary>
    /// <param name="TotalMembers">Every member, the monarch among them.</param>
    /// <param name="TotalVassals">The followers of the member that this is sent to or about.</param>
    public readonly record struct AllegianceProfile(uint TotalMembers, uint TotalVassals, AllegianceHierarchy Hierarchy) : IMessageStructure<AllegianceProfile>
    {
        public static int MinSize => 88;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TotalMembers);
            writer.WriteUInt32(TotalVassals);
            Hierarchy.Write(ref writer);
        }

        public static AllegianceProfile Read(ref MessageReader reader)
        {
            var totalMembers = reader.ReadUInt32();
            var totalVassals = reader.ReadUInt32();
            var hierarchy = AllegianceHierarchy.Read(ref reader);

            return new AllegianceProfile(totalMembers, totalVassals, hierarchy);
        }
    }
}
