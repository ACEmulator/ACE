namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Recalls to the character's lifestone.
    /// </summary>
    public readonly record struct GameActionTeleToLifestone : IGameAction<GameActionTeleToLifestone>
    {
        public static GameActionType ActionType => GameActionType.TeleToLifestone;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTeleToLifestone message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
