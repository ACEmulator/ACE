namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Clears the allegiance's name.
    /// </summary>
    public readonly record struct GameActionClearAllegianceName : IGameAction<GameActionClearAllegianceName>
    {
        public static GameActionType ActionType => GameActionType.ClearAllegianceName;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionClearAllegianceName message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
