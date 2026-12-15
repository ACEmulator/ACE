namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Shows or hides the hooks of the player's house.
    /// </summary>
    public readonly record struct GameActionSetHooksVisibility(bool Visible) : IGameAction<GameActionSetHooksVisibility>
    {
        public static GameActionType ActionType => GameActionType.SetHooksVisibility;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Visible ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetHooksVisibility message)
        {
            var visible = reader.ReadUInt32() != 0;

            message = new GameActionSetHooksVisibility(visible);

            return !reader.Failed;
        }
    }
}
