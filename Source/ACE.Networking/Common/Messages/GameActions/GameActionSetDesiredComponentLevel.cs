namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Sets how many of a spell component the player wants to carry.
    /// </summary>
    public readonly record struct GameActionSetDesiredComponentLevel(uint ComponentClassId, uint Amount) : IGameAction<GameActionSetDesiredComponentLevel>
    {
        public static GameActionType ActionType => GameActionType.SetDesiredComponentLevel;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ComponentClassId);
            writer.WriteUInt32(Amount);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetDesiredComponentLevel message)
        {
            var componentClassId = reader.ReadUInt32();
            var amount = reader.ReadUInt32();

            message = new GameActionSetDesiredComponentLevel(componentClassId, amount);

            return !reader.Failed;
        }
    }
}
