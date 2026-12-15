using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Starts a motion of the player's character. ACE has no handler for it.<para />
    /// retail: CM_Movement::Event_DoMovementCommand
    /// </summary>
    public readonly record struct GameActionDoMovementCommand(MotionCommand Motion, float Speed, HoldKey HoldKey) : IGameAction<GameActionDoMovementCommand>
    {
        public static GameActionType ActionType => GameActionType.DoMovementCommand;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Motion);
            writer.WriteSingle(Speed);
            writer.WriteUInt32((uint)HoldKey);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionDoMovementCommand message)
        {
            var motion = (MotionCommand)reader.ReadUInt32();
            var speed = reader.ReadSingle();
            var holdKey = (HoldKey)reader.ReadUInt32();

            message = new GameActionDoMovementCommand(motion, speed, holdKey);

            return !reader.Failed;
        }
    }
}
