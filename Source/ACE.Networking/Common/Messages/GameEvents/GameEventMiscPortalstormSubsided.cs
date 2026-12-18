namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The portal storm is over.
    /// </summary>
    public readonly record struct GameEventMiscPortalstormSubsided : IGameEvent<GameEventMiscPortalstormSubsided>
    {
        public static GameEventType EventType => GameEventType.MiscPortalstormSubsided;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMiscPortalstormSubsided message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
