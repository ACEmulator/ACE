namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Breaks the allegiance to a patron or with a vassal.
    /// </summary>
    public readonly record struct GameActionBreakAllegiance(uint TargetId) : IGameAction<GameActionBreakAllegiance>
    {
        public static GameActionType ActionType => GameActionType.BreakAllegiance;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TargetId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBreakAllegiance message)
        {
            var targetId = reader.ReadUInt32();

            message = new GameActionBreakAllegiance(targetId);

            return !reader.Failed;
        }
    }
}
