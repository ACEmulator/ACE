namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Splits a stack, and drops the new stack on the ground.
    /// </summary>
    public readonly record struct GameActionStackableSplitTo3D(uint StackId, int Amount) : IGameAction<GameActionStackableSplitTo3D>
    {
        public static GameActionType ActionType => GameActionType.StackableSplitTo3D;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(StackId);
            writer.WriteInt32(Amount);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionStackableSplitTo3D message)
        {
            var stackId = reader.ReadUInt32();
            var amount = reader.ReadInt32();

            message = new GameActionStackableSplitTo3D(stackId, amount);

            return !reader.Failed;
        }
    }
}
