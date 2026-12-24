namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Sets the allegiance's message of the day.
    /// </summary>
    public readonly record struct GameActionSetMotd(string Text) : IGameAction<GameActionSetMotd>
    {
        public static GameActionType ActionType => GameActionType.SetMotd;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetMotd message)
        {
            var text = reader.ReadString16();

            message = new GameActionSetMotd(text);

            return !reader.Failed;
        }
    }
}
