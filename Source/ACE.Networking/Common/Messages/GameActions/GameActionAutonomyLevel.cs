namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Tells the server how much of its own movement the client does. ACE has no handler for it.<para />
    /// retail: CM_Movement::Event_AutonomyLevel
    /// </summary>
    public readonly record struct GameActionAutonomyLevel(uint Level) : IGameAction<GameActionAutonomyLevel>
    {
        public static GameActionType ActionType => GameActionType.AutonomyLevel;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Level);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAutonomyLevel message)
        {
            var level = reader.ReadUInt32();

            message = new GameActionAutonomyLevel(level);

            return !reader.Failed;
        }
    }
}
