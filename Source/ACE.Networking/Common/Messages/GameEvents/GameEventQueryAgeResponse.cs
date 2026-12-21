namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's question about a character's age.
    /// </summary>
    /// <param name="TargetName">Empty for the player's own character.</param>
    public readonly record struct GameEventQueryAgeResponse(string TargetName, string Age) : IGameEvent<GameEventQueryAgeResponse>
    {
        public static GameEventType EventType => GameEventType.QueryAgeResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(TargetName);
            writer.WriteString16(Age);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventQueryAgeResponse message)
        {
            var targetName = reader.ReadString16();
            var age = reader.ReadString16();

            message = new GameEventQueryAgeResponse(targetName, age);

            return !reader.Failed;
        }
    }
}
