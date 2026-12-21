namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks another player to trade.
    /// </summary>
    public readonly record struct GameActionOpenTradeNegotiations(uint PartnerId) : IGameAction<GameActionOpenTradeNegotiations>
    {
        public static GameActionType ActionType => GameActionType.OpenTradeNegotiations;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PartnerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionOpenTradeNegotiations message)
        {
            var partnerId = reader.ReadUInt32();

            message = new GameActionOpenTradeNegotiations(partnerId);

            return !reader.Failed;
        }
    }
}
