namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The player's house has no guests any longer.
    /// </summary>
    public readonly record struct GameActionRemoveAllPermanentGuests : IGameAction<GameActionRemoveAllPermanentGuests>
    {
        public static GameActionType ActionType => GameActionType.RemoveAllPermanentGuests;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveAllPermanentGuests message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
