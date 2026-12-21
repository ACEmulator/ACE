namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Lets a character loot the player's corpses.
    /// </summary>
    public readonly record struct GameActionAddPlayerPermission(string PlayerName) : IGameAction<GameActionAddPlayerPermission>
    {
        public static GameActionType ActionType => GameActionType.AddPlayerPermission;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddPlayerPermission message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionAddPlayerPermission(playerName);

            return !reader.Failed;
        }
    }
}
