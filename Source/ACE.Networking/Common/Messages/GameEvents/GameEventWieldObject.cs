using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player now wields or wears an object.
    /// </summary>
    public readonly record struct GameEventWieldObject(uint ObjectId, EquipMask Location) : IGameEvent<GameEventWieldObject>
    {
        public static GameEventType EventType => GameEventType.WieldObject;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Location);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventWieldObject message)
        {
            var objectId = reader.ReadUInt32();
            var location = (EquipMask)reader.ReadUInt32();

            message = new GameEventWieldObject(objectId, location);

            return !reader.Failed;
        }
    }
}
