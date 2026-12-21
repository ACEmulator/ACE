using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An object was taken out of a trade window. ACE never sends it.<para />
    /// retail: CM_Trade::DispatchUI_Recv_RemoveFromTrade
    /// </summary>
    /// <param name="Side">Whose side of the window.</param>
    public readonly record struct GameEventRemoveFromTrade(uint ObjectId, TradeSide Side) : IGameEvent<GameEventRemoveFromTrade>
    {
        public static GameEventType EventType => GameEventType.RemoveFromTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Side);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventRemoveFromTrade message)
        {
            var objectId = reader.ReadUInt32();
            var side = (TradeSide)reader.ReadUInt32();

            message = new GameEventRemoveFromTrade(objectId, side);

            return !reader.Failed;
        }
    }
}
