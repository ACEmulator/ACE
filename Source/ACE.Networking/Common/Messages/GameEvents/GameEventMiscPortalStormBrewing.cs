namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Too many players are in one place: a portal storm is brewing.
    /// </summary>
    /// <param name="Extent">How near the storm is, from 0 to 1.</param>
    public readonly record struct GameEventMiscPortalStormBrewing(float Extent) : IGameEvent<GameEventMiscPortalStormBrewing>
    {
        public static GameEventType EventType => GameEventType.MiscPortalStormBrewing;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteSingle(Extent);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMiscPortalStormBrewing message)
        {
            var extent = reader.ReadSingle();

            message = new GameEventMiscPortalStormBrewing(extent);

            return !reader.Failed;
        }
    }
}
