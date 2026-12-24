namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Squelches every character of a character's account, or no longer.
    /// </summary>
    public readonly record struct GameActionModifyAccountSquelch(bool Squelch, string PlayerName) : IGameAction<GameActionModifyAccountSquelch>
    {
        public static GameActionType ActionType => GameActionType.ModifyAccountSquelch;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Squelch ? 1 : 0));
            writer.WriteString16(PlayerName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionModifyAccountSquelch message)
        {
            var squelch = reader.ReadUInt32() != 0;
            var playerName = reader.ReadString16();

            message = new GameActionModifyAccountSquelch(squelch, playerName);

            return !reader.Failed;
        }
    }
}
