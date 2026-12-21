namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Shows one of the titles that the character has.
    /// </summary>
    public readonly record struct GameActionTitleSet(uint TitleId) : IGameAction<GameActionTitleSet>
    {
        public static GameActionType ActionType => GameActionType.TitleSet;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TitleId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTitleSet message)
        {
            var titleId = reader.ReadUInt32();

            message = new GameActionTitleSet(titleId);

            return !reader.Failed;
        }
    }
}
