namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Shows text after the character's name, as in "Name waves."<para />
    /// retail: CM_Communication::Event_Emote
    /// </summary>
    public readonly record struct GameActionEmote(string Text) : IGameAction<GameActionEmote>
    {
        public static GameActionType ActionType => GameActionType.Emote;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionEmote message)
        {
            var text = reader.ReadString16();

            message = new GameActionEmote(text);

            return !reader.Failed;
        }
    }
}
