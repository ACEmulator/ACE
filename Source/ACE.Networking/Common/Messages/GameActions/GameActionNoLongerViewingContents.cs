namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The player has closed a container.
    /// </summary>
    public readonly record struct GameActionNoLongerViewingContents(uint ContainerId) : IGameAction<GameActionNoLongerViewingContents>
    {
        public static GameActionType ActionType => GameActionType.NoLongerViewingContents;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ContainerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionNoLongerViewingContents message)
        {
            var containerId = reader.ReadUInt32();

            message = new GameActionNoLongerViewingContents(containerId);

            return !reader.Failed;
        }
    }
}
