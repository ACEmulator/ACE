namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// An emote that the character also acts out.<para />
    /// retail: CM_Communication::Event_SoulEmote
    /// </summary>
    public readonly record struct GameActionSoulEmote(string Text) : IGameAction<GameActionSoulEmote>
    {
        public static GameActionType ActionType => GameActionType.SoulEmote;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSoulEmote message)
        {
            var text = reader.ReadString16();

            message = new GameActionSoulEmote(text);

            return !reader.Failed;
        }
    }
}
