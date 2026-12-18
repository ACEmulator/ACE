namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A member has left the fellowship.
    /// </summary>
    public readonly record struct GameEventFellowshipQuit(uint PlayerId) : IGameEvent<GameEventFellowshipQuit>
    {
        public static GameEventType EventType => GameEventType.FellowshipQuit;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PlayerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFellowshipQuit message)
        {
            var playerId = reader.ReadUInt32();

            message = new GameEventFellowshipQuit(playerId);

            return !reader.Failed;
        }
    }
}
