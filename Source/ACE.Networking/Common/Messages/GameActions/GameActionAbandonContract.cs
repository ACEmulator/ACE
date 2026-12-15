namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Gives up a contract.
    /// </summary>
    public readonly record struct GameActionAbandonContract(uint ContractId) : IGameAction<GameActionAbandonContract>
    {
        public static GameActionType ActionType => GameActionType.AbandonContract;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ContractId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAbandonContract message)
        {
            var contractId = reader.ReadUInt32();

            message = new GameActionAbandonContract(contractId);

            return !reader.Failed;
        }
    }
}
