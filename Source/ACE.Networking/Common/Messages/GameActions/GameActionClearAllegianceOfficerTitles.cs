namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Clears the names of the allegiance's levels of officers.
    /// </summary>
    public readonly record struct GameActionClearAllegianceOfficerTitles : IGameAction<GameActionClearAllegianceOfficerTitles>
    {
        public static GameActionType ActionType => GameActionType.ClearAllegianceOfficerTitles;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionClearAllegianceOfficerTitles message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
