namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The player's character jumps, for a client that leaves its movement to the server. ACE has no handler for it.<para />
    /// retail: CM_Movement::Event_Jump_NonAutonomous
    /// </summary>
    /// <param name="Extent">How hard, from 0 to 1.</param>
    public readonly record struct GameActionJumpNonAutonomous(float Extent) : IGameAction<GameActionJumpNonAutonomous>
    {
        public static GameActionType ActionType => GameActionType.JumpNonAutonomous;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteSingle(Extent);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionJumpNonAutonomous message)
        {
            var extent = reader.ReadSingle();

            message = new GameActionJumpNonAutonomous(extent);

            return !reader.Failed;
        }
    }
}
