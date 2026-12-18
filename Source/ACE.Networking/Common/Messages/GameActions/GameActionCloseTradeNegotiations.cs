namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Ends the trade.
    /// </summary>
    public readonly record struct GameActionCloseTradeNegotiations : IGameAction<GameActionCloseTradeNegotiations>
    {
        public static GameActionType ActionType => GameActionType.CloseTradeNegotiations;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionCloseTradeNegotiations message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
