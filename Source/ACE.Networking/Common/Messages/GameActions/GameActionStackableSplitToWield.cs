using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Splits a stack, and wields the new stack.
    /// </summary>
    public readonly record struct GameActionStackableSplitToWield(uint StackId, EquipMask Location, int Amount) : IGameAction<GameActionStackableSplitToWield>
    {
        public static GameActionType ActionType => GameActionType.StackableSplitToWield;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(StackId);
            writer.WriteUInt32((uint)Location);
            writer.WriteInt32(Amount);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionStackableSplitToWield message)
        {
            var stackId = reader.ReadUInt32();
            var location = (EquipMask)reader.ReadUInt32();
            var amount = reader.ReadInt32();

            message = new GameActionStackableSplitToWield(stackId, location, amount);

            return !reader.Failed;
        }
    }
}
