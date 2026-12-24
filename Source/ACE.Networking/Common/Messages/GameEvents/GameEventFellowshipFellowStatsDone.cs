namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request for the vitals of their fellows is complete. ACE never sends it.<para />
    /// retail: CM_Fellowship::DispatchUI_FellowStatsDone
    /// </summary>
    public readonly record struct GameEventFellowshipFellowStatsDone : IGameEvent<GameEventFellowshipFellowStatsDone>
    {
        public static GameEventType EventType => GameEventType.FellowshipFellowStatsDone;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFellowshipFellowStatsDone message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
