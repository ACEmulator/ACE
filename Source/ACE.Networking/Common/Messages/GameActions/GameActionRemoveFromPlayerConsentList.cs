namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Gives up the permission to loot a character's corpses.
    /// </summary>
    public readonly record struct GameActionRemoveFromPlayerConsentList(string PlayerName) : IGameAction<GameActionRemoveFromPlayerConsentList>
    {
        public static GameActionType ActionType => GameActionType.RemoveFromPlayerConsentList;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveFromPlayerConsentList message)
        {
            var playerName = reader.ReadString16();

            message = new GameActionRemoveFromPlayerConsentList(playerName);

            return !reader.Failed;
        }
    }
}
