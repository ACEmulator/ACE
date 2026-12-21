namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the allegiance's message of the day.
    /// </summary>
    public readonly record struct GameActionQueryMotd : IGameAction<GameActionQueryMotd>
    {
        public static GameActionType ActionType => GameActionType.QueryMotd;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryMotd message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
