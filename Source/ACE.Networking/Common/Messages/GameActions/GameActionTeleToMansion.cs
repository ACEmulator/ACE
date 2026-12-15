namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Recalls to the allegiance's mansion.
    /// </summary>
    public readonly record struct GameActionTeleToMansion : IGameAction<GameActionTeleToMansion>
    {
        public static GameActionType ActionType => GameActionType.TeleToMansion;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTeleToMansion message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
