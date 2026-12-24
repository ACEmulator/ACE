namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The portal storm has taken the player away.
    /// </summary>
    public readonly record struct GameEventMiscPortalStorm : IGameEvent<GameEventMiscPortalStorm>
    {
        public static GameEventType EventType => GameEventType.MiscPortalStorm;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMiscPortalStorm message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
