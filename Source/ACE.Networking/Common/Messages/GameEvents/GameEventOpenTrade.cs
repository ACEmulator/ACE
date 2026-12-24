namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A trade window opens. ACE never sends it.<para />
    /// retail: CM_Trade::DispatchUI_Recv_OpenTrade
    /// </summary>
    public readonly record struct GameEventOpenTrade(uint SourceId) : IGameEvent<GameEventOpenTrade>
    {
        public static GameEventType EventType => GameEventType.OpenTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SourceId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventOpenTrade message)
        {
            var sourceId = reader.ReadUInt32();

            message = new GameEventOpenTrade(sourceId);

            return !reader.Failed;
        }
    }
}
