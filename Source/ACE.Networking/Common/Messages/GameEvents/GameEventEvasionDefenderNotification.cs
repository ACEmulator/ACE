namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player evaded an attack.
    /// </summary>
    public readonly record struct GameEventEvasionDefenderNotification(string AttackerName) : IGameEvent<GameEventEvasionDefenderNotification>
    {
        public static GameEventType EventType => GameEventType.EvasionDefenderNotification;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(AttackerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventEvasionDefenderNotification message)
        {
            var attackerName = reader.ReadString16();

            message = new GameEventEvasionDefenderNotification(attackerName);

            return !reader.Failed;
        }
    }
}
