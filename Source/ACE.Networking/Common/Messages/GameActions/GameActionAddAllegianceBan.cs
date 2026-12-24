namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Bans a character from the allegiance.
    /// </summary>
    public readonly record struct GameActionAddAllegianceBan(string PlayerName) : IGameAction<GameActionAddAllegianceBan>
    {
        public static GameActionType ActionType => GameActionType.AddAllegianceBan;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddAllegianceBan message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionAddAllegianceBan(playerName);

            return !reader.Failed;
        }
    }
}
