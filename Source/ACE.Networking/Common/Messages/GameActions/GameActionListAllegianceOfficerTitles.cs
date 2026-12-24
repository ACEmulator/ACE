namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the names of the allegiance's levels of officers.
    /// </summary>
    public readonly record struct GameActionListAllegianceOfficerTitles : IGameAction<GameActionListAllegianceOfficerTitles>
    {
        public static GameActionType ActionType => GameActionType.ListAllegianceOfficerTitles;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionListAllegianceOfficerTitles message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
