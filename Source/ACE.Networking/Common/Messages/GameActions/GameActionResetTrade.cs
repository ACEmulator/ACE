namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Clears what the player offered in the trade.
    /// </summary>
    public readonly record struct GameActionResetTrade : IGameAction<GameActionResetTrade>
    {
        public static GameActionType ActionType => GameActionType.ResetTrade;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionResetTrade message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
