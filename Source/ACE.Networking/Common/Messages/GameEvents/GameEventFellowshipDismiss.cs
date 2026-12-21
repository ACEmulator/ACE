namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A member was put out of the fellowship.
    /// </summary>
    public readonly record struct GameEventFellowshipDismiss(uint PlayerId) : IGameEvent<GameEventFellowshipDismiss>
    {
        public static GameEventType EventType => GameEventType.FellowshipDismiss;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PlayerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFellowshipDismiss message)
        {
            var playerId = reader.ReadUInt32();

            message = new GameEventFellowshipDismiss(playerId);

            return !reader.Failed;
        }
    }
}
