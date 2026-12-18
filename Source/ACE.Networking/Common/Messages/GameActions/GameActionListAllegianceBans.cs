namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks who is banned from the allegiance.
    /// </summary>
    public readonly record struct GameActionListAllegianceBans : IGameAction<GameActionListAllegianceBans>
    {
        public static GameActionType ActionType => GameActionType.ListAllegianceBans;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionListAllegianceBans message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
