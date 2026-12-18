namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Recalls to a player killer lite arena.
    /// </summary>
    public readonly record struct GameActionTeleToPklArena : IGameAction<GameActionTeleToPklArena>
    {
        public static GameActionType ActionType => GameActionType.TeleToPklArena;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTeleToPklArena message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
