namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A line of text that the client shows for a moment over the game view, not in the chat window.<para />
    /// retail: CM_Communication::DispatchUI_TransientString
    /// </summary>
    public readonly record struct GameEventCommunicationTransientString(string Text) : IGameEvent<GameEventCommunicationTransientString>
    {
        public static GameEventType EventType => GameEventType.CommunicationTransientString;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventCommunicationTransientString message)
        {
            var text = reader.ReadString16();

            message = new GameEventCommunicationTransientString(text);

            return !reader.Failed;
        }
    }
}
