namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Recalls to a player killer arena.
    /// </summary>
    public readonly record struct GameActionTeleToPkArena : IGameAction<GameActionTeleToPkArena>
    {
        public static GameActionType ActionType => GameActionType.TeleToPkArena;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTeleToPkArena message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
