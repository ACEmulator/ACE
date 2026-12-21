namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts a character out of the allegiance's chat.
    /// </summary>
    public readonly record struct GameActionAllegianceChatBoot(string PlayerName, string Reason) : IGameAction<GameActionAllegianceChatBoot>
    {
        public static GameActionType ActionType => GameActionType.AllegianceChatBoot;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
            writer.WriteString16(Reason);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAllegianceChatBoot message)
        {
            var playerName = reader.ReadString16();
            var reason = reader.ReadString16();

            message = new GameActionAllegianceChatBoot(playerName, reason);

            return !reader.Failed;
        }
    }
}
