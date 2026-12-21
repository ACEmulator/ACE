namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Becomes a player killer lite.
    /// </summary>
    public readonly record struct GameActionEnterPkLite : IGameAction<GameActionEnterPkLite>
    {
        public static GameActionType ActionType => GameActionType.EnterPkLite;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionEnterPkLite message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
