namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// An officer of the allegiance is one no longer.
    /// </summary>
    public readonly record struct GameActionRemoveAllegianceOfficer(string PlayerName) : IGameAction<GameActionRemoveAllegianceOfficer>
    {
        public static GameActionType ActionType => GameActionType.RemoveAllegianceOfficer;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveAllegianceOfficer message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionRemoveAllegianceOfficer(playerName);

            return !reader.Failed;
        }
    }
}
