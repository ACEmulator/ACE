using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Accepts a trade as the client sees it. The server answers with a failure when it sees the trade otherwise.
    /// </summary>
    public readonly record struct GameActionAcceptTrade(TradeState Trade) : IGameAction<GameActionAcceptTrade>
    {
        public static GameActionType ActionType => GameActionType.AcceptTrade;

        public void Write(ref MessageWriter writer)
        {
            Trade.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAcceptTrade message)
        {
            var trade = TradeState.Read(ref reader);

            message = new GameActionAcceptTrade(trade);

            return !reader.Failed;
        }
    }
}
