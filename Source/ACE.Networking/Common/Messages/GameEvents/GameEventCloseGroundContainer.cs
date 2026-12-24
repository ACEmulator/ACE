namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A container in the world that the player had open is closed.
    /// </summary>
    public readonly record struct GameEventCloseGroundContainer(uint ContainerId) : IGameEvent<GameEventCloseGroundContainer>
    {
        public static GameEventType EventType => GameEventType.CloseGroundContainer;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ContainerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventCloseGroundContainer message)
        {
            var containerId = reader.ReadUInt32();

            message = new GameEventCloseGroundContainer(containerId);

            return !reader.Failed;
        }
    }
}
