namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks about a member of the allegiance.
    /// </summary>
    public readonly record struct GameActionAllegianceInfoRequest(string PlayerName) : IGameAction<GameActionAllegianceInfoRequest>
    {
        public static GameActionType ActionType => GameActionType.AllegianceInfoRequest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAllegianceInfoRequest message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionAllegianceInfoRequest(playerName);

            return !reader.Failed;
        }
    }
}
