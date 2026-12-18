namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Opens the player's house to everyone, or closes it.
    /// </summary>
    public readonly record struct GameActionSetOpenHouseStatus(bool Open) : IGameAction<GameActionSetOpenHouseStatus>
    {
        public static GameActionType ActionType => GameActionType.SetOpenHouseStatus;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Open ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetOpenHouseStatus message)
        {
            var open = reader.ReadUInt32() != 0;

            message = new GameActionSetOpenHouseStatus(open);

            return !reader.Failed;
        }
    }
}
