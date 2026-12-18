namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Says something to one character, by name.<para />
    /// retail: CM_Communication::Event_TalkDirectByName
    /// </summary>
    /// <param name="TargetName">As the player typed it, so it can have spaces around it.</param>
    public readonly record struct GameActionTell(string Text, string TargetName) : IGameAction<GameActionTell>
    {
        public static GameActionType ActionType => GameActionType.Tell;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
            writer.WriteString16(TargetName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTell message)
        {
            var text = reader.ReadString16();
            var targetName = reader.ReadString16();

            message = new GameActionTell(text, targetName);

            return !reader.Failed;
        }
    }
}
