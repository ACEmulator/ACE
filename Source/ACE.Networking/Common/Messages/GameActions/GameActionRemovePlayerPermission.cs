namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// No longer lets a character loot the player's corpses.
    /// </summary>
    public readonly record struct GameActionRemovePlayerPermission(string PlayerName) : IGameAction<GameActionRemovePlayerPermission>
    {
        public static GameActionType ActionType => GameActionType.RemovePlayerPermission;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemovePlayerPermission message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionRemovePlayerPermission(playerName);

            return !reader.Failed;
        }
    }
}
