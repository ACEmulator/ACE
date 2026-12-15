namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Makes a member an officer of the allegiance.
    /// </summary>
    public readonly record struct GameActionSetAllegianceOfficer(string PlayerName, uint Level) : IGameAction<GameActionSetAllegianceOfficer>
    {
        public static GameActionType ActionType => GameActionType.SetAllegianceOfficer;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
            writer.WriteUInt32(Level);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetAllegianceOfficer message)
        {
            var playerName = reader.ReadString16();
            var level = reader.ReadUInt32();

            message = new GameActionSetAllegianceOfficer(playerName, level);

            return !reader.Failed;
        }
    }
}
