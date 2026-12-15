using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The server did not move an object as the player asked: the client puts it back.
    /// </summary>
    public readonly record struct GameEventInventoryServerSaveFailed(uint ObjectId, WeenieError Error) : IGameEvent<GameEventInventoryServerSaveFailed>
    {
        public static GameEventType EventType => GameEventType.InventoryServerSaveFailed;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventInventoryServerSaveFailed message)
        {
            var objectId = reader.ReadUInt32();
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventInventoryServerSaveFailed(objectId, error);

            return !reader.Failed;
        }
    }
}
