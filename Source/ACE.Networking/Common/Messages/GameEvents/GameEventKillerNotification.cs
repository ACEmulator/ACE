namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player killed something.
    /// </summary>
    public readonly record struct GameEventKillerNotification(string Text) : IGameEvent<GameEventKillerNotification>
    {
        public static GameEventType EventType => GameEventType.KillerNotification;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventKillerNotification message)
        {
            var text = reader.ReadString16();

            message = new GameEventKillerNotification(text);

            return !reader.Failed;
        }
    }
}
