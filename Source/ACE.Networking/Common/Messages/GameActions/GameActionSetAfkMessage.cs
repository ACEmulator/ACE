namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Sets what those who tell the player hear while the player is away.
    /// </summary>
    public readonly record struct GameActionSetAfkMessage(string Text) : IGameAction<GameActionSetAfkMessage>
    {
        public static GameActionType ActionType => GameActionType.SetAfkMessage;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetAfkMessage message)
        {
            var text = reader.ReadString16();

            message = new GameActionSetAfkMessage(text);

            return !reader.Failed;
        }
    }
}
