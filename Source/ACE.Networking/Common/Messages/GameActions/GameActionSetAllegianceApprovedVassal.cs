namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Approves a character to swear to a locked allegiance.
    /// </summary>
    public readonly record struct GameActionSetAllegianceApprovedVassal(string PlayerName) : IGameAction<GameActionSetAllegianceApprovedVassal>
    {
        public static GameActionType ActionType => GameActionType.SetAllegianceApprovedVassal;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetAllegianceApprovedVassal message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionSetAllegianceApprovedVassal(playerName);

            return !reader.Failed;
        }
    }
}
