namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The character kills itself.
    /// </summary>
    public readonly record struct GameActionSuicide : IGameAction<GameActionSuicide>
    {
        public static GameActionType ActionType => GameActionType.Suicide;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSuicide message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
