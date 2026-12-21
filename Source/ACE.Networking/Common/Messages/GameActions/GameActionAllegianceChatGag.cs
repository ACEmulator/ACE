namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Keeps a character from talking in the allegiance's chat, or lets them talk again.
    /// </summary>
    public readonly record struct GameActionAllegianceChatGag(string PlayerName, bool Gagged) : IGameAction<GameActionAllegianceChatGag>
    {
        public static GameActionType ActionType => GameActionType.AllegianceChatGag;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
            writer.WriteUInt32((uint)(Gagged ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAllegianceChatGag message)
        {
            var playerName = reader.ReadString16();
            var gagged = reader.ReadUInt32() != 0;

            message = new GameActionAllegianceChatGag(playerName, gagged);

            return !reader.Failed;
        }
    }
}
