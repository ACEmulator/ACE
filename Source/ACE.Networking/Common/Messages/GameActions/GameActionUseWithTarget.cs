namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Uses an object on another.
    /// </summary>
    public readonly record struct GameActionUseWithTarget(uint SourceId, uint TargetId) : IGameAction<GameActionUseWithTarget>
    {
        public static GameActionType ActionType => GameActionType.UseWithTarget;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SourceId);
            writer.WriteUInt32(TargetId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionUseWithTarget message)
        {
            var sourceId = reader.ReadUInt32();
            var targetId = reader.ReadUInt32();

            message = new GameActionUseWithTarget(sourceId, targetId);

            return !reader.Failed;
        }
    }
}
