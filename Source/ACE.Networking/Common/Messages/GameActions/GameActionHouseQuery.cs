namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks about the player's house.
    /// </summary>
    public readonly record struct GameActionHouseQuery : IGameAction<GameActionHouseQuery>
    {
        public static GameActionType ActionType => GameActionType.HouseQuery;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionHouseQuery message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
