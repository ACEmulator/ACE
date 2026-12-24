namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A trade between two players begins.
    /// </summary>
    /// <param name="Stamp">ACE sends 0.</param>
    public readonly record struct GameEventRegisterTrade(uint InitiatorId, uint PartnerId, long Stamp) : IGameEvent<GameEventRegisterTrade>
    {
        public static GameEventType EventType => GameEventType.RegisterTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(InitiatorId);
            writer.WriteUInt32(PartnerId);
            writer.WriteInt64(Stamp);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventRegisterTrade message)
        {
            var initiatorId = reader.ReadUInt32();
            var partnerId = reader.ReadUInt32();
            var stamp = reader.ReadInt64();

            message = new GameEventRegisterTrade(initiatorId, partnerId, stamp);

            return !reader.Failed;
        }
    }
}
