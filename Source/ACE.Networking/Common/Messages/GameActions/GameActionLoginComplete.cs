namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The client has left the portal space and shows the world.
    /// </summary>
    public readonly record struct GameActionLoginComplete : IGameAction<GameActionLoginComplete>
    {
        public static GameActionType ActionType => GameActionType.LoginComplete;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionLoginComplete message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
