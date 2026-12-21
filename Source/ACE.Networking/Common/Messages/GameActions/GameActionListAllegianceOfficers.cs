namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the allegiance's officers.
    /// </summary>
    public readonly record struct GameActionListAllegianceOfficers : IGameAction<GameActionListAllegianceOfficers>
    {
        public static GameActionType ActionType => GameActionType.ListAllegianceOfficers;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionListAllegianceOfficers message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
