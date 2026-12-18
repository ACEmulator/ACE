namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Recalls to the marketplace.
    /// </summary>
    public readonly record struct GameActionTeleToMarketPlace : IGameAction<GameActionTeleToMarketPlace>
    {
        public static GameActionType ActionType => GameActionType.TeleToMarketPlace;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTeleToMarketPlace message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
