namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Recalls to the character's house.
    /// </summary>
    public readonly record struct GameActionTeleToHouse : IGameAction<GameActionTeleToHouse>
    {
        public static GameActionType ActionType => GameActionType.TeleToHouse;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTeleToHouse message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
