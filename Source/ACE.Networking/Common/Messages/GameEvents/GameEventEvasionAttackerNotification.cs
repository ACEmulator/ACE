namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player's attack was evaded.
    /// </summary>
    public readonly record struct GameEventEvasionAttackerNotification(string DefenderName) : IGameEvent<GameEventEvasionAttackerNotification>
    {
        public static GameEventType EventType => GameEventType.EvasionAttackerNotification;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(DefenderName);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventEvasionAttackerNotification message)
        {
            var defenderName = reader.ReadString16();

            message = new GameEventEvasionAttackerNotification(defenderName);

            return !reader.Failed;
        }
    }
}
