namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Says something aloud. A text that starts with @ is a command for the server.<para />
    /// retail: CM_Communication::Event_Talk
    /// </summary>
    public readonly record struct GameActionTalk(string Text) : IGameAction<GameActionTalk>
    {
        public static GameActionType ActionType => GameActionType.Talk;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTalk message)
        {
            var text = reader.ReadString16();

            message = new GameActionTalk(text);

            return !reader.Failed;
        }
    }
}
