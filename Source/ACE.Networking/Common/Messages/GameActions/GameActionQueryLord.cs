namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks who owns a house.
    /// </summary>
    public readonly record struct GameActionQueryLord(uint LordId) : IGameAction<GameActionQueryLord>
    {
        public static GameActionType ActionType => GameActionType.QueryLord;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(LordId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryLord message)
        {
            var lordId = reader.ReadUInt32();

            message = new GameActionQueryLord(lordId);

            return !reader.Failed;
        }
    }
}
