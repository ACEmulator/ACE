namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// When the current rent period of the player's house began.
    /// </summary>
    /// <param name="RentTime">In seconds since 1970.</param>
    public readonly record struct GameEventUpdateRentTime(uint RentTime) : IGameEvent<GameEventUpdateRentTime>
    {
        public static GameEventType EventType => GameEventType.UpdateRentTime;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(RentTime);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventUpdateRentTime message)
        {
            var rentTime = reader.ReadUInt32();

            message = new GameEventUpdateRentTime(rentTime);

            return !reader.Failed;
        }
    }
}
