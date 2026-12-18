namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the fellowship as it is now.
    /// </summary>
    /// <param name="PanelOpen">Whether the fellowship panel is showing.</param>
    public readonly record struct GameActionFellowshipUpdateRequest(bool PanelOpen) : IGameAction<GameActionFellowshipUpdateRequest>
    {
        public static GameActionType ActionType => GameActionType.FellowshipUpdateRequest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(PanelOpen ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFellowshipUpdateRequest message)
        {
            var panelOpen = reader.ReadUInt32() != 0;

            message = new GameActionFellowshipUpdateRequest(panelOpen);

            return !reader.Failed;
        }
    }
}
