using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// An object's motions: the interpreter of the motions it is told to make, and the manager of its moves to places and objects.
    /// </summary>
    public sealed class MovementManager
    {
        public readonly PhysicsObj PhysicsObj;

        public readonly MotionInterp MotionInterpreter;
        public readonly MoveToManager MoveToManager;

        public MovementManager(PhysicsObj obj, WeenieObject weenie)
        {
            PhysicsObj = obj;

            MotionInterpreter = new MotionInterp(obj, weenie);
            MoveToManager = new MoveToManager(obj, weenie);
        }

        public void CancelMoveTo(WeenieError error)
        {
            MoveToManager.CancelMoveTo(error);
        }

        public void EnterDefaultState()
        {
            MotionInterpreter.EnterDefaultState();
        }

        public void HandleExitWorld()
        {
            MotionInterpreter.HandleExitWorld();
        }

        public void HandleUpdateTarget(in TargetInfo targetInfo)
        {
            MoveToManager.HandleUpdateTarget(targetInfo);
        }

        public void HitGround()
        {
            MotionInterpreter.HitGround();
            MoveToManager.HitGround();
        }

        public bool IsMovingTo()
        {
            return MoveToManager.IsMovingTo();
        }

        public void LeaveGround()
        {
            MotionInterpreter.LeaveGround();
        }

        public void MotionDone(uint motion, bool success)
        {
            MotionInterpreter.MotionDone(success);
        }

        public WeenieError PerformMovement(in MovementStruct mvs)
        {
            PhysicsObj.SetActive(true);

            switch (mvs.Type)
            {
                case MovementType.RawCommand:
                case MovementType.InterpretedCommand:
                case MovementType.StopRawCommand:
                case MovementType.StopInterpretedCommand:
                case MovementType.StopCompletely:
                    return MotionInterpreter.PerformMovement(mvs);

                case MovementType.MoveToObject:
                case MovementType.MoveToPosition:
                case MovementType.TurnToObject:
                case MovementType.TurnToHeading:
                    return MoveToManager.PerformMovement(mvs);

                default:
                    return WeenieError.GeneralMovementFailure;
            }
        }

        public void ReportExhaustion()
        {
            MotionInterpreter.ReportExhaustion();
        }

        public void SetWeenieObject(WeenieObject weenie)
        {
            MotionInterpreter.SetWeenieObject(weenie);
            MoveToManager.SetWeenieObject(weenie);
        }

        public void UseTime()
        {
            MoveToManager.UseTime();
        }

        public bool MotionsPending()
        {
            return MotionInterpreter.MotionsPending();
        }

        public void MoveToInterpretedState(InterpretedMotionState state)
        {
            MotionInterpreter.MoveToInterpretedState(state);
        }
    }
}
