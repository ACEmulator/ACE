namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts some of a stack onto another stack.
    /// </summary>
    public readonly record struct GameActionStackableMerge(uint FromId, uint ToId, int Amount) : IGameAction<GameActionStackableMerge>
    {
        public static GameActionType ActionType => GameActionType.StackableMerge;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(FromId);
            writer.WriteUInt32(ToId);
            writer.WriteInt32(Amount);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionStackableMerge message)
        {
            var fromId = reader.ReadUInt32();
            var toId = reader.ReadUInt32();
            var amount = reader.ReadInt32();

            message = new GameActionStackableMerge(fromId, toId, amount);

            return !reader.Failed;
        }
    }
}
