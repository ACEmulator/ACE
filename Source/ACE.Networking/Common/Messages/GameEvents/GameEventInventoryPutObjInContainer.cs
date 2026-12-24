using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An object is now in a container.
    /// </summary>
    /// <param name="Slot">The place in the container, from 0.</param>
    /// <param name="ContainerType">Whether the object is itself a container or a pack of foci.</param>
    public readonly record struct GameEventInventoryPutObjInContainer(
        uint ObjectId,
        uint ContainerId,
        uint Slot,
        ContainerType ContainerType) : IGameEvent<GameEventInventoryPutObjInContainer>
    {
        public static GameEventType EventType => GameEventType.InventoryPutObjInContainer;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32(ContainerId);
            writer.WriteUInt32(Slot);
            writer.WriteUInt32((uint)ContainerType);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventInventoryPutObjInContainer message)
        {
            var objectId = reader.ReadUInt32();
            var containerId = reader.ReadUInt32();
            var slot = reader.ReadUInt32();
            var containerType = (ContainerType)reader.ReadUInt32();

            message = new GameEventInventoryPutObjInContainer(objectId, containerId, slot, containerType);

            return !reader.Failed;
        }
    }
}
