namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Recalls to the allegiance's hometown.
    /// </summary>
    public readonly record struct GameActionRecallAllegianceHometown : IGameAction<GameActionRecallAllegianceHometown>
    {
        public static GameActionType ActionType => GameActionType.RecallAllegianceHometown;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRecallAllegianceHometown message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
