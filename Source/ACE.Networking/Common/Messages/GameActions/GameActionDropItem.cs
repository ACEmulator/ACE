namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Drops an object on the ground.
    /// </summary>
    public readonly record struct GameActionDropItem(uint ObjectId) : IGameAction<GameActionDropItem>
    {
        public static GameActionType ActionType => GameActionType.DropItem;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionDropItem message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameActionDropItem(objectId);

            return !reader.Failed;
        }
    }
}
