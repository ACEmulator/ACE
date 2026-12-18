namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A notice about a house that was bought, rented or abandoned.
    /// </summary>
    /// <param name="NoticeType">Which notice the client shows. ACE sends 2.</param>
    public readonly record struct GameEventHouseTransaction(uint NoticeType) : IGameEvent<GameEventHouseTransaction>
    {
        public static GameEventType EventType => GameEventType.HouseTransaction;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(NoticeType);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventHouseTransaction message)
        {
            var noticeType = reader.ReadUInt32();

            message = new GameEventHouseTransaction(noticeType);

            return !reader.Failed;
        }
    }
}
