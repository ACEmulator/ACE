namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Gives up the player's house.
    /// </summary>
    public readonly record struct GameActionAbandonHouse : IGameAction<GameActionAbandonHouse>
    {
        public static GameActionType ActionType => GameActionType.AbandonHouse;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAbandonHouse message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
