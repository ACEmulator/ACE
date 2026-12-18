using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An object could not be put into the trade.
    /// </summary>
    public readonly record struct GameEventTradeFailure(uint ObjectId, WeenieError Reason) : IGameEvent<GameEventTradeFailure>
    {
        public static GameEventType EventType => GameEventType.TradeFailure;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Reason);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventTradeFailure message)
        {
            var objectId = reader.ReadUInt32();
            var reason = (WeenieError)reader.ReadUInt32();

            message = new GameEventTradeFailure(objectId, reason);

            return !reader.Failed;
        }
    }
}
