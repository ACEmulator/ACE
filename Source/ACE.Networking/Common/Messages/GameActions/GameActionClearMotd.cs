namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Clears the allegiance's message of the day.
    /// </summary>
    public readonly record struct GameActionClearMotd : IGameAction<GameActionClearMotd>
    {
        public static GameActionType ActionType => GameActionType.ClearMotd;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionClearMotd message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
