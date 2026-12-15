namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Leaves the fellowship.
    /// </summary>
    /// <param name="Disband">The leader ends the fellowship for everyone.</param>
    public readonly record struct GameActionFellowshipQuit(bool Disband) : IGameAction<GameActionFellowshipQuit>
    {
        public static GameActionType ActionType => GameActionType.FellowshipQuit;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Disband ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFellowshipQuit message)
        {
            var disband = reader.ReadUInt32() != 0;

            message = new GameActionFellowshipQuit(disband);

            return !reader.Failed;
        }
    }
}
