using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The trade is over.
    /// </summary>
    public readonly record struct GameEventCloseTrade(EndTradeReason Reason) : IGameEvent<GameEventCloseTrade>
    {
        public static GameEventType EventType => GameEventType.CloseTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Reason);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventCloseTrade message)
        {
            var reason = (EndTradeReason)reader.ReadUInt32();

            message = new GameEventCloseTrade(reason);

            return !reader.Failed;
        }
    }
}
