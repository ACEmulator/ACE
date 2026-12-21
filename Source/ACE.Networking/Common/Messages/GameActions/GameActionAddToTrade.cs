namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Offers an object in the trade.
    /// </summary>
    public readonly record struct GameActionAddToTrade(uint ObjectId, uint Slot) : IGameAction<GameActionAddToTrade>
    {
        public static GameActionType ActionType => GameActionType.AddToTrade;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32(Slot);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddToTrade message)
        {
            var objectId = reader.ReadUInt32();
            var slot = reader.ReadUInt32();

            message = new GameActionAddToTrade(objectId, slot);

            return !reader.Failed;
        }
    }
}
