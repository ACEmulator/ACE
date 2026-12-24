namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts everyone out of the player's house.
    /// </summary>
    public readonly record struct GameActionBootEveryone : IGameAction<GameActionBootEveryone>
    {
        public static GameActionType ActionType => GameActionType.BootEveryone;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBootEveryone message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
