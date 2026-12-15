namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One of the contracts of the player's character, and how far it is.<para />
    /// retail: CContractTracker::Pack
    /// </summary>
    public readonly record struct ContractTracker(
        uint Version,
        uint ContractId,
        ContractStage Stage,
        double TimeWhenDone,
        double TimeWhenRepeats) : IMessageStructure<ContractTracker>
    {
        public static int MinSize => 28;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Version);
            writer.WriteUInt32(ContractId);
            writer.WriteUInt32((uint)Stage);
            writer.WriteDouble(TimeWhenDone);
            writer.WriteDouble(TimeWhenRepeats);
        }

        public static ContractTracker Read(ref MessageReader reader)
        {
            var version = reader.ReadUInt32();
            var contractId = reader.ReadUInt32();
            var stage = (ContractStage)reader.ReadUInt32();
            var timeWhenDone = reader.ReadDouble();
            var timeWhenRepeats = reader.ReadDouble();

            return new ContractTracker(version, contractId, stage, timeWhenDone, timeWhenRepeats);
        }
    }
}
