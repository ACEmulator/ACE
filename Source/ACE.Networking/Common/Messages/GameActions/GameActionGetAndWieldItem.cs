using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Wields or wears an object.
    /// </summary>
    public readonly record struct GameActionGetAndWieldItem(uint ObjectId, EquipMask Location) : IGameAction<GameActionGetAndWieldItem>
    {
        public static GameActionType ActionType => GameActionType.GetAndWieldItem;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Location);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionGetAndWieldItem message)
        {
            var objectId = reader.ReadUInt32();
            var location = (EquipMask)reader.ReadUInt32();

            message = new GameActionGetAndWieldItem(objectId, location);

            return !reader.Failed;
        }
    }
}
