namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Moves an object into a container, which can be the character.
    /// </summary>
    /// <param name="Slot">The place in the container, from 0.</param>
    public readonly record struct GameActionPutItemInContainer(uint ObjectId, uint ContainerId, int Slot) : IGameAction<GameActionPutItemInContainer>
    {
        public static GameActionType ActionType => GameActionType.PutItemInContainer;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32(ContainerId);
            writer.WriteInt32(Slot);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionPutItemInContainer message)
        {
            var objectId = reader.ReadUInt32();
            var containerId = reader.ReadUInt32();
            var slot = reader.ReadInt32();

            message = new GameActionPutItemInContainer(objectId, containerId, slot);

            return !reader.Failed;
        }
    }
}
