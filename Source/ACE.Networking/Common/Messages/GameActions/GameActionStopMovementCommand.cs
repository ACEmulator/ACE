using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Stops a motion of the player's character. ACE has no handler for it.<para />
    /// retail: CM_Movement::Event_StopMovementCommand
    /// </summary>
    public readonly record struct GameActionStopMovementCommand(MotionCommand Motion, HoldKey HoldKey) : IGameAction<GameActionStopMovementCommand>
    {
        public static GameActionType ActionType => GameActionType.StopMovementCommand;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Motion);
            writer.WriteUInt32((uint)HoldKey);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionStopMovementCommand message)
        {
            var motion = (MotionCommand)reader.ReadUInt32();
            var holdKey = (HoldKey)reader.ReadUInt32();

            message = new GameActionStopMovementCommand(motion, holdKey);

            return !reader.Failed;
        }
    }
}
