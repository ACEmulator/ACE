namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts a character out of the allegiance.
    /// </summary>
    /// <param name="AccountBoot">Every character of the account, not this one only.</param>
    public readonly record struct GameActionBreakAllegianceBoot(string PlayerName, bool AccountBoot) : IGameAction<GameActionBreakAllegianceBoot>
    {
        public static GameActionType ActionType => GameActionType.BreakAllegianceBoot;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
            writer.WriteUInt32((uint)(AccountBoot ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBreakAllegianceBoot message)
        {
            var playerName = reader.ReadString16();
            var accountBoot = reader.ReadUInt32() != 0;

            message = new GameActionBreakAllegianceBoot(playerName, accountBoot);

            return !reader.Failed;
        }
    }
}
