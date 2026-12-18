namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A contract in the table of the contracts of the player's character.
    /// </summary>
    public readonly record struct ContractTrackerEntry(uint ContractId, ContractTracker Tracker) : ITableEntry<ContractTrackerEntry>
    {
        public static int MinSize => 32;

        public uint Key => (uint)ContractId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ContractId);
            Tracker.Write(ref writer);
        }

        public static ContractTrackerEntry Read(ref MessageReader reader)
        {
            var contractId = reader.ReadUInt32();
            var tracker = ContractTracker.Read(ref reader);

            return new ContractTrackerEntry(contractId, tracker);
        }
    }
}
