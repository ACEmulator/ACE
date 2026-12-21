namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An object has left the player's inventory for the world.
    /// </summary>
    public readonly record struct GameEventInventoryPutObjectIn3D(uint ObjectId) : IGameEvent<GameEventInventoryPutObjectIn3D>
    {
        public static GameEventType EventType => GameEventType.InventoryPutObjectIn3D;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventInventoryPutObjectIn3D message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameEventInventoryPutObjectIn3D(objectId);

            return !reader.Failed;
        }
    }
}
