namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A portal storm is about to break.
    /// </summary>
    /// <param name="Extent">How near the storm is, from 0 to 1.</param>
    public readonly record struct GameEventMiscPortalStormImminent(float Extent) : IGameEvent<GameEventMiscPortalStormImminent>
    {
        public static GameEventType EventType => GameEventType.MiscPortalStormImminent;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteSingle(Extent);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMiscPortalStormImminent message)
        {
            var extent = reader.ReadSingle();

            message = new GameEventMiscPortalStormImminent(extent);

            return !reader.Failed;
        }
    }
}
