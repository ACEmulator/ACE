namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A member of the player's allegiance has logged in or out.
    /// </summary>
    public readonly record struct GameEventAllegianceLoginNotification(uint PlayerId, bool IsLoggedIn) : IGameEvent<GameEventAllegianceLoginNotification>
    {
        public static GameEventType EventType => GameEventType.AllegianceLoginNotification;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PlayerId);
            writer.WriteUInt32((uint)(IsLoggedIn ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAllegianceLoginNotification message)
        {
            var playerId = reader.ReadUInt32();
            var isLoggedIn = reader.ReadUInt32() != 0;

            message = new GameEventAllegianceLoginNotification(playerId, isLoggedIn);

            return !reader.Failed;
        }
    }
}
