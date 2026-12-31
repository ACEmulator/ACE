using ACE.Entity;

namespace ACE.Server.Network.Structure
{
    public class MovementInvalid
    {
        public MovementData MovementData;

        public InterpretedMotionState State;    // set of movement / animation data
        public ObjectGuid StickyObject;         // choose valid sections by masking against MotionFlags: 0x1 - object to stick to

        public MovementInvalid(MovementData movementData)
        {
            MovementData = movementData;
            State = new InterpretedMotionState(movementData);
        }

        public MovementInvalid(MovementData movementData, InterpretedMotionState state)
        {
            MovementData = movementData;
            State = state;
            state.BuildMovementFlags();
        }
    }
}
