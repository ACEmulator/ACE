namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Empties a place on the shortcut bar.
    /// </summary>
    public readonly record struct GameActionRemoveShortCut(uint Index) : IGameAction<GameActionRemoveShortCut>
    {
        public static GameActionType ActionType => GameActionType.RemoveShortCut;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Index);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveShortCut message)
        {
            var index = reader.ReadUInt32();

            message = new GameActionRemoveShortCut(index);

            return !reader.Failed;
        }
    }
}
