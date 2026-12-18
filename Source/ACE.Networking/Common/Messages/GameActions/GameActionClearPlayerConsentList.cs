namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Gives up every permission that others gave the player to loot their corpses.
    /// </summary>
    public readonly record struct GameActionClearPlayerConsentList : IGameAction<GameActionClearPlayerConsentList>
    {
        public static GameActionType ActionType => GameActionType.ClearPlayerConsentList;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionClearPlayerConsentList message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
