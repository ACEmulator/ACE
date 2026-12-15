namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for the player's allegiance as it is now.
    /// </summary>
    /// <param name="PanelOpen">Whether the allegiance panel is showing.</param>
    public readonly record struct GameActionAllegianceUpdateRequest(bool PanelOpen) : IGameAction<GameActionAllegianceUpdateRequest>
    {
        public static GameActionType ActionType => GameActionType.AllegianceUpdateRequest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(PanelOpen ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAllegianceUpdateRequest message)
        {
            var panelOpen = reader.ReadUInt32() != 0;

            message = new GameActionAllegianceUpdateRequest(panelOpen);

            return !reader.Failed;
        }
    }
}
