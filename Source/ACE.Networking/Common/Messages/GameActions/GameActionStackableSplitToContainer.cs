namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Splits a stack, and puts the new stack into a container.
    /// </summary>
    /// <param name="Slot">The place in the container, from 0.</param>
    public readonly record struct GameActionStackableSplitToContainer(
        uint StackId,
        uint ContainerId,
        int Slot,
        int Amount) : IGameAction<GameActionStackableSplitToContainer>
    {
        public static GameActionType ActionType => GameActionType.StackableSplitToContainer;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(StackId);
            writer.WriteUInt32(ContainerId);
            writer.WriteInt32(Slot);
            writer.WriteInt32(Amount);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionStackableSplitToContainer message)
        {
            var stackId = reader.ReadUInt32();
            var containerId = reader.ReadUInt32();
            var slot = reader.ReadInt32();
            var amount = reader.ReadInt32();

            message = new GameActionStackableSplitToContainer(stackId, containerId, slot, amount);

            return !reader.Failed;
        }
    }
}
