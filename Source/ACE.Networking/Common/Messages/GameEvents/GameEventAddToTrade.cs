using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An object was put into a trade window.
    /// </summary>
    /// <param name="Side">Whose side of the window.</param>
    /// <param name="Slot">ACE sends 0.</param>
    public readonly record struct GameEventAddToTrade(uint ObjectId, TradeSide Side, uint Slot) : IGameEvent<GameEventAddToTrade>
    {
        public static GameEventType EventType => GameEventType.AddToTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Side);
            writer.WriteUInt32(Slot);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAddToTrade message)
        {
            var objectId = reader.ReadUInt32();
            var side = (TradeSide)reader.ReadUInt32();
            var slot = reader.ReadUInt32();

            message = new GameEventAddToTrade(objectId, side, slot);

            return !reader.Failed;
        }
    }
}
