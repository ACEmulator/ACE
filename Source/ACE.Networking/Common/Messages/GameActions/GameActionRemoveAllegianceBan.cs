namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Lifts the ban of a character from the allegiance.
    /// </summary>
    public readonly record struct GameActionRemoveAllegianceBan(string PlayerName) : IGameAction<GameActionRemoveAllegianceBan>
    {
        public static GameActionType ActionType => GameActionType.RemoveAllegianceBan;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveAllegianceBan message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionRemoveAllegianceBan(playerName);

            return !reader.Failed;
        }
    }
}
