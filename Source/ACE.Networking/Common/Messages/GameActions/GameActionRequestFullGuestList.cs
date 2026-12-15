namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the guests of the player's house.
    /// </summary>
    public readonly record struct GameActionRequestFullGuestList : IGameAction<GameActionRequestFullGuestList>
    {
        public static GameActionType ActionType => GameActionType.RequestFullGuestList;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRequestFullGuestList message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
