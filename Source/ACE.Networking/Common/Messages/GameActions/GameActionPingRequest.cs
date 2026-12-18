namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks the server for a ping response.
    /// </summary>
    public readonly record struct GameActionPingRequest : IGameAction<GameActionPingRequest>
    {
        public static GameActionType ActionType => GameActionType.PingRequest;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionPingRequest message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
