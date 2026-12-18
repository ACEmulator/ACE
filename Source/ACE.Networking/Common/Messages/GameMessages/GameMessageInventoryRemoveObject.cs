namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object is gone from the player's inventory.
    /// </summary>
    public readonly record struct GameMessageInventoryRemoveObject(uint ObjectId) : IGameMessage<GameMessageInventoryRemoveObject>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.InventoryRemoveObject;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageInventoryRemoveObject message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameMessageInventoryRemoveObject(objectId);

            return !reader.Failed;
        }
    }
}
