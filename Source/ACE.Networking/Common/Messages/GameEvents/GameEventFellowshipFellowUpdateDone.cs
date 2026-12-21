namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request for their fellowship is complete.
    /// </summary>
    public readonly record struct GameEventFellowshipFellowUpdateDone : IGameEvent<GameEventFellowshipFellowUpdateDone>
    {
        public static GameEventType EventType => GameEventType.FellowshipFellowUpdateDone;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFellowshipFellowUpdateDone message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
