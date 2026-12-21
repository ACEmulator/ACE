namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Takes back the acceptance of the trade.
    /// </summary>
    public readonly record struct GameActionDeclineTrade : IGameAction<GameActionDeclineTrade>
    {
        public static GameActionType ActionType => GameActionType.DeclineTrade;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionDeclineTrade message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
