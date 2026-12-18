namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the names of the game's own channels.
    /// </summary>
    public readonly record struct GameActionIndexChannels : IGameAction<GameActionIndexChannels>
    {
        public static GameActionType ActionType => GameActionType.IndexChannels;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionIndexChannels message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
