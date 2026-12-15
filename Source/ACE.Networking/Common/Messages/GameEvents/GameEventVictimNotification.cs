namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player was killed.
    /// </summary>
    public readonly record struct GameEventVictimNotification(string Text) : IGameEvent<GameEventVictimNotification>
    {
        public static GameEventType EventType => GameEventType.VictimNotification;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventVictimNotification message)
        {
            var text = reader.ReadString16();

            message = new GameEventVictimNotification(text);

            return !reader.Failed;
        }
    }
}
