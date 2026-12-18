namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Text that the client shows in a window of its own, which the player has to dismiss.<para />
    /// retail: CM_Communication::DispatchUI_PopUpString
    /// </summary>
    public readonly record struct GameEventPopupString(string Text) : IGameEvent<GameEventPopupString>
    {
        public static GameEventType EventType => GameEventType.PopupString;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventPopupString message)
        {
            var text = reader.ReadString16();

            message = new GameEventPopupString(text);

            return !reader.Failed;
        }
    }
}
