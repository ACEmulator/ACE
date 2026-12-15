namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the allegiance's name.
    /// </summary>
    public readonly record struct GameActionQueryAllegianceName : IGameAction<GameActionQueryAllegianceName>
    {
        public static GameActionType ActionType => GameActionType.QueryAllegianceName;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryAllegianceName message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
