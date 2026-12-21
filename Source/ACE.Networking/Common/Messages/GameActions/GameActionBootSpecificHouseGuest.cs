namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts a character out of the player's house.
    /// </summary>
    public readonly record struct GameActionBootSpecificHouseGuest(string PlayerName) : IGameAction<GameActionBootSpecificHouseGuest>
    {
        public static GameActionType ActionType => GameActionType.BootSpecificHouseGuest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBootSpecificHouseGuest message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionBootSpecificHouseGuest(playerName);

            return !reader.Failed;
        }
    }
}
