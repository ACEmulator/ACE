namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The allegiance has no officers any longer.
    /// </summary>
    public readonly record struct GameActionClearAllegianceOfficers : IGameAction<GameActionClearAllegianceOfficers>
    {
        public static GameActionType ActionType => GameActionType.ClearAllegianceOfficers;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionClearAllegianceOfficers message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
