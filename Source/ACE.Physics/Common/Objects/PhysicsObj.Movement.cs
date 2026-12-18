using System.Collections.Generic;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    // Motions, moves to places and objects, what holds an object in place, and the objects that watch one another.
    public partial class PhysicsObj
    {
        /// <summary>
        /// Null for an object without a motion table that has not been told to move.
        /// </summary>
        public MovementManager MovementManager;

        /// <summary>
        /// Null until the object is first stuck, held or brought to a reported place.
        /// </summary>
        public PositionManager PositionManager;

        /// <summary>
        /// Null until the object first watches another or is watched.
        /// </summary>
        public TargetManager TargetManager;

        private List<AnimationHook> animHooks;

        /// <summary>
        /// What the animation frames that were played in this update ask for.
        /// </summary>
        public List<AnimationHook> AnimHooks => animHooks ??= new List<AnimationHook>();

        /// <summary>
        /// Whether an update of the object would do something. Only for an object with a movement manager: without one this throws.
        /// </summary>
        public bool IsMovingOrAnimating => IsAnimating || !PartArray.Sequence.IsFirstCyclic() || CachedVelocity != Vector3.Zero || Velocity != Vector3.Zero ||
            MovementManager.MotionInterpreter.InterpretedState.HasCommands() || MovementManager.MoveToManager.Initialized;

        public bool IsSticky => PositionManager != null && PositionManager.StickyManager != null && PositionManager.StickyManager.TargetId != 0;

        /// <summary>
        /// Notes something an animation frame asks for. It happens at the end of the update that played the frame.
        /// </summary>
        public void AddAnimHook(AnimationHook hook)
        {
            animHooks ??= new List<AnimationHook>();
            animHooks.Add(hook);
        }

        private void ProcessHooks()
        {
            if (animHooks == null)
                return;

            // of what a frame can ask for, only the end of an animation matters to the physics
            for (var i = 0; i < animHooks.Count; i++)
            {
                if (animHooks[i].HookType == AnimationHookType.AnimationDone)
                    HookAnimDone();
            }

            animHooks.Clear();
        }

        public void HookAnimDone()
        {
            if (PartArray != null)
                PartArray.AnimationDone(true);
        }

        public void CheckForCompletedMotions()
        {
            if (PartArray != null)
                PartArray.CheckForCompletedMotions();
        }

        public void ConstrainTo(in WorldPosition pos, float startDistance, float maxDistance)
        {
            MakePositionManager();

            PositionManager.ConstrainTo(pos, startDistance, maxDistance);
        }

        public WeenieError DoInterpretedMotion(uint motion, in MovementParameters movementParams)
        {
            if (PartArray == null)
                return WeenieError.GeneralMovementFailure;

            return PartArray.DoInterpretedMotion(motion, movementParams);
        }

        /// <summary>
        /// Starts a motion as its player asked for it.
        /// </summary>
        public WeenieError DoMotion(uint motion, in MovementParameters movementParams)
        {
            LastMoveWasAutonomous = true;

            if (MovementManager == null)
                return WeenieError.NoAnimationTable;

            return MovementManager.PerformMovement(new MovementStruct(MovementType.RawCommand, motion, movementParams));
        }

        /// <summary>
        /// The object watched has told where it is, or is gone.
        /// </summary>
        public void HandleUpdateTarget(in TargetInfo targetInfo)
        {
            if (targetInfo.ContextId != 0)
                return;

            if (MovementManager != null)
                MovementManager.HandleUpdateTarget(targetInfo);

            if (PositionManager != null)
                PositionManager.HandleUpdateTarget(targetInfo);
        }

        public void InitializeMotionTables()
        {
            if (PartArray != null)
                PartArray.InitializeMotionTables();
        }

        public InterpretedMotionState InqInterpretedMotionState()
        {
            return MovementManager == null ? null : MovementManager.MotionInterpreter.InterpretedState;
        }

        public RawMotionState InqRawMotionState()
        {
            return MovementManager == null ? null : MovementManager.MotionInterpreter.RawState;
        }

        public void InterpolateTo(in WorldPosition pos, bool keepHeading)
        {
            MakePositionManager();

            PositionManager.InterpolateTo(pos, keepHeading);
        }

        public bool IsFullyConstrained()
        {
            return PositionManager != null && PositionManager.IsFullyConstrained();
        }

        public bool IsInterpolating()
        {
            return PositionManager != null && PositionManager.IsInterpolating();
        }

        public bool IsMovingTo()
        {
            return MovementManager != null && MovementManager.IsMovingTo();
        }

        public void MakeMovementManager(bool initMotion)
        {
            if (MovementManager != null)
                return;

            MovementManager = new MovementManager(this, WeenieObj);

            if (initMotion)
                MovementManager.EnterDefaultState();

            if ((State & PhysicsState.Static) == 0)
            {
                if ((TransientState & TransientStateFlags.Active) == 0)
                    UpdateTime = World.CurrentTime;

                TransientState |= TransientStateFlags.Active;
            }
        }

        public void MakePositionManager()
        {
            if (PositionManager != null)
                return;

            PositionManager = new PositionManager(this);

            if ((State & PhysicsState.Static) == 0)
            {
                if ((TransientState & TransientStateFlags.Active) == 0)
                    UpdateTime = World.CurrentTime;

                TransientState |= TransientStateFlags.Active;
            }
        }

        /// <summary>
        /// The movement manager that a move or a turn to somewhere makes for an object that has none.
        /// In a server's world, unlike <see cref="MakeMovementManager"/>, this leaves the object not active, as ACE.Server's physics does.
        /// </summary>
        private void MakeMovementManagerForMove()
        {
            if (MovementManager != null)
                return;

            // retail: the object is active from then on
            if (!World.IsServer)
            {
                MakeMovementManager(true);
                return;
            }

            MovementManager = new MovementManager(this, WeenieObj);
            MovementManager.EnterDefaultState();

            if ((State & PhysicsState.Static) == 0)
            {
                if ((TransientState & TransientStateFlags.Active) == 0)
                    UpdateTime = World.CurrentTime;

                TransientState &= ~TransientStateFlags.Active;
            }
        }

        /// <summary>
        /// One of the object's motions has ended.
        /// </summary>
        public void MotionDone(uint motion, bool success)
        {
            if (MovementManager != null)
                MovementManager.MotionDone(motion, success);
        }

        public void MoveToObject(PhysicsObj obj, in MovementParameters movementParams)
        {
            MakeMovementManagerForMove();

            var height = obj.PartArray != null ? obj.PartArray.GetHeight() : 0;
            var radius = obj.PartArray != null ? obj.PartArray.GetRadius() : 0;

            var parent = obj.Parent != null ? obj.Parent : obj;

            MoveToObjectInternal(obj, parent.Id, radius, height, movementParams);
        }

        private void MoveToObjectInternal(PhysicsObj obj, uint topLevelId, float objRadius, float objHeight, in MovementParameters movementParams)
        {
            MakeMovementManagerForMove();

            var mvs = new MovementStruct(MovementType.MoveToObject);

            mvs.TopLevelId = topLevelId;
            mvs.Radius = objRadius;
            mvs.ObjectId = obj.Id;
            mvs.Params = movementParams;
            mvs.Height = objHeight;

            MovementManager.PerformMovement(mvs);
        }

        /// <summary>
        /// Only for an object with a movement manager: without one this throws.
        /// </summary>
        public void MoveToPosition(in WorldPosition pos, in MovementParameters movementParams)
        {
            var mvs = new MovementStruct(MovementType.MoveToPosition);

            mvs.Position = pos;
            mvs.Params = movementParams;

            MovementManager.PerformMovement(mvs);
        }

        /// <summary>
        /// Drops the animations that lead from one motion to the next, and ends the motions that waited for them.
        /// </summary>
        public void RemoveLinkAnimations()
        {
            if (PartArray != null)
                PartArray.HandleEnterWorld();
        }

        public void StopCompletely(bool sendEvent)
        {
            if (MovementManager == null)
                return;

            MovementManager.PerformMovement(new MovementStruct(MovementType.StopCompletely));
        }

        public void StopCompletelyInternal()
        {
            if (PartArray != null)
                PartArray.StopCompletelyInternal();
        }

        public void StopInterpolating()
        {
            if (PositionManager != null)
                PositionManager.StopInterpolating();
        }

        public WeenieError StopInterpretedMotion(uint motion, in MovementParameters movementParams)
        {
            if (PartArray == null)
                return WeenieError.GeneralMovementFailure;

            return PartArray.StopInterpretedMotion(motion, movementParams);
        }

        /// <summary>
        /// Stops a motion as its player asked for it.
        /// </summary>
        public WeenieError StopMotion(uint motion, in MovementParameters movementParams, bool sendEvent)
        {
            LastMoveWasAutonomous = true;

            if (MovementManager == null)
                return WeenieError.NoAnimationTable;

            return MovementManager.PerformMovement(new MovementStruct(MovementType.StopRawCommand, motion, movementParams));
        }

        public void TurnToHeading(in MovementParameters movementParams)
        {
            MakeMovementManagerForMove();

            var mvs = new MovementStruct(MovementType.TurnToHeading);

            mvs.Params = movementParams;

            MovementManager.PerformMovement(mvs);
        }

        public bool TurnToObject(PhysicsObj obj, in MovementParameters movementParams)
        {
            if (obj == null)
                return false;

            var parent = obj.Parent != null ? obj.Parent : obj;

            TurnToObjectInternal(obj.Id, parent.Id, movementParams);

            return true;
        }

        private void TurnToObjectInternal(uint objectId, uint topLevelId, in MovementParameters movementParams)
        {
            MakeMovementManagerForMove();

            var mvs = new MovementStruct(MovementType.TurnToObject);

            mvs.ObjectId = objectId;
            mvs.TopLevelId = topLevelId;
            mvs.Params = movementParams;

            MovementManager.PerformMovement(mvs);
        }

        public void AddVoyeur(uint objectId, float radius, double quantum)
        {
            TargetManager ??= new TargetManager(this);

            TargetManager.AddVoyeur(objectId, radius, quantum);
        }

        public void CancelMoveTo()
        {
            if (MovementManager != null)
                MovementManager.CancelMoveTo(WeenieError.ActionCancelled);
        }

        public void ClearTarget()
        {
            if (TargetManager != null)
                TargetManager.ClearTarget();
        }

        /// <summary>
        /// The object's motion interpreter. An object without a movement manager gets one. In a server's world, unlike elsewhere, only an
        /// object that does not move is then made active, as ACE.Server's physics does.
        /// </summary>
        public MotionInterp GetMotionInterp()
        {
            if (MovementManager == null && !World.IsServer)
                MakeMovementManager(true);

            if (MovementManager == null)
            {
                MovementManager = new MovementManager(this, WeenieObj);
                MovementManager.EnterDefaultState();

                if ((State & PhysicsState.Static) != 0)
                {
                    if ((TransientState & TransientStateFlags.Active) != 0)
                        UpdateTime = World.CurrentTime;

                    TransientState |= TransientStateFlags.Active;
                }
            }

            return MovementManager.MotionInterpreter;
        }

        public PositionManager GetPositionManager()
        {
            MakePositionManager();

            return PositionManager;
        }

        public uint GetStickyObject()
        {
            return PositionManager == null ? 0 : PositionManager.GetStickyObjectId();
        }

        public double GetTargetQuantum()
        {
            if (TargetManager == null || !TargetManager.HasTarget)
                return 0.0f;

            return TargetManager.TargetInfo.Quantum;
        }

        public bool MotionsPending()
        {
            return IsAnimating;
        }

        public void ReceiveTargetUpdate(in TargetInfo info)
        {
            if (TargetManager != null)
                TargetManager.ReceiveUpdate(info);
        }

        public bool RemoveVoyeur(uint objectId)
        {
            return TargetManager != null && TargetManager.RemoveVoyeur(objectId);
        }

        public void ReportExhaustion()
        {
            if (MovementManager != null)
                MovementManager.ReportExhaustion();
        }

        public void SetTarget(uint contextId, uint objectId, float radius, double quantum)
        {
            TargetManager ??= new TargetManager(this);

            TargetManager.SetTarget(contextId, objectId, radius, quantum);
        }

        public void SetTargetQuantum(double quantum)
        {
            if (TargetManager != null)
                TargetManager.SetTargetQuantum(quantum);
        }

        /// <summary>
        /// Holds the object beside another, for a second.
        /// </summary>
        public void StickToObject(uint objectId)
        {
            MakePositionManager();

            var target = World.GetObject(objectId);

            if (target == null)
                return;

            // as ACE.Server's physics has it: the target's parent is not looked at, this object's own is taken
            if (target.Parent != null)
                target = Parent;

            if (target.PartArray != null)
                PositionManager.StickTo(target.Id, target.PartArray.GetRadius(), target.PartArray.GetHeight());
            else
                PositionManager.StickTo(target.Id, 0, 0);
        }

        /// <summary>
        /// The object is about to be somewhere else at once: what it does and what holds it ends, and its watchers are told.
        /// </summary>
        public void TeleportHook()
        {
            if (MovementManager != null)
                MovementManager.CancelMoveTo(WeenieError.ITeleported);

            if (PositionManager != null)
            {
                PositionManager.Unstick();
                PositionManager.StopInterpolating();
                PositionManager.Unconstrain();
            }

            if (TargetManager != null)
            {
                TargetManager.ClearTarget();
                TargetManager.NotifyVoyeurOfEvent(TargetStatus.Teleported);
            }

            ReportCollisionEnd(true);
        }

        public void UnstickFromObject()
        {
            if (PositionManager != null)
                PositionManager.Unstick();
        }

        private bool HasMovementManager => MovementManager != null;

        private void ManagersSetWeenieObj(WeenieObject weenie)
        {
            if (MovementManager != null)
                MovementManager.SetWeenieObject(weenie);
        }

        private void ManagersMotionTableChanged(uint motionTableId)
        {
            MovementManager = null;

            if (motionTableId != 0)
                MakeMovementManager(true);
        }

        private void ManagersExitWorld()
        {
            if (MovementManager != null)
                MovementManager.HandleExitWorld();

            if (PositionManager != null)
                PositionManager.Unstick();

            if (TargetManager != null)
            {
                TargetManager.ClearTarget();
                TargetManager.NotifyVoyeurOfEvent(TargetStatus.ExitWorld);
            }
        }

        private void ManagersLeaveGround()
        {
            if (MovementManager != null)
                MovementManager.LeaveGround();
        }

        private void ManagersHitGround()
        {
            if (MovementManager != null)
                MovementManager.HitGround();
        }

        private void ManagersAdjustOffset(ref WorldFrame offsetFrame, double quantum)
        {
            if (PositionManager != null)
                PositionManager.AdjustOffset(ref offsetFrame, quantum);
        }

        private void ManagersUseTime()
        {
            if (TargetManager != null)
                TargetManager.HandleTargetting();

            if (MovementManager != null)
                MovementManager.UseTime();

            if (PartArray != null)
                PartArray.HandleMovement();

            if (PositionManager != null)
                PositionManager.UseTime();
        }

        // Scripts and particles are for the eye: a server plays none, and nothing here does yet.
        private bool PlayScriptInternal(uint scriptId)
        {
            return false;
        }
    }
}
