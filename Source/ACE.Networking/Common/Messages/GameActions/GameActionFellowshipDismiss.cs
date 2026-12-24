namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts a member out of the fellowship.
    /// </summary>
    public readonly record struct GameActionFellowshipDismiss(uint PlayerId) : IGameAction<GameActionFellowshipDismiss>
    {
        public static GameActionType ActionType => GameActionType.FellowshipDismiss;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PlayerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFellowshipDismiss message)
        {
            var playerId = reader.ReadUInt32();

            message = new GameActionFellowshipDismiss(playerId);

            return !reader.Failed;
        }
    }
}
