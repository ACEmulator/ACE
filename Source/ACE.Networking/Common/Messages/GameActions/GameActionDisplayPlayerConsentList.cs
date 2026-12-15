namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks whose corpses the player may loot.
    /// </summary>
    public readonly record struct GameActionDisplayPlayerConsentList : IGameAction<GameActionDisplayPlayerConsentList>
    {
        public static GameActionType ActionType => GameActionType.DisplayPlayerConsentList;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionDisplayPlayerConsentList message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
