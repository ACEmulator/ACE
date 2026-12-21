using System;
using System.Collections.Generic;
using System.Numerics;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Turns the motions an object is told to make into the motions it does make: it works out running and walking backwards,
    /// holds back what an object in the air cannot do, and keeps the list of motions that have started and not ended.
    /// </summary>
    public sealed class MotionInterp
    {
        public const float BackwardsFactor = 6.4999998e-1f;
        public const float MaxSidestepAnimRate = 3.0f;
        public const float RunAnimSpeed = 4.0f;
        public const float RunTurnFactor = 1.5f;
        public const float SidestepAnimSpeed = 1.25f;
        public const float SidestepFactor = 0.5f;
        public const float WalkAnimSpeed = 3.1199999f;

        public readonly PhysicsObj PhysicsObj;

        public WeenieObject WeenieObj;

        /// <summary>
        /// False until <see cref="EnterDefaultState"/>. Until then no movement is applied.
        /// </summary>
        public bool Initted;

        public RawMotionState RawState = new RawMotionState();
        public InterpretedMotionState InterpretedState = new InterpretedMotionState();

        public float CurrentSpeedFactor = 1.0f;
        public bool StandingLongJump;
        public float JumpExtent;
        public int ServerActionStamp;
        public float MyRunRate = 1.0f;

        /// <summary>
        /// The motions that have started and not ended, oldest first. The object counts as animating while there is one.
        /// </summary>
        public readonly Queue<MotionNode> PendingMotions = new Queue<MotionNode>();

        public MotionInterp(PhysicsObj obj, WeenieObject weenie)
        {
            PhysicsObj = obj;
            WeenieObj = weenie;
        }

        public WeenieError DoInterpretedMotion(uint motion, in MovementParameters movementParams)
        {
            var result = WeenieError.None;

            if (ContactAllowsMove(motion))
            {
                if (StandingLongJump && (motion == (uint)MotionCommand.WalkForward || motion == (uint)MotionCommand.RunForward || motion == (uint)MotionCommand.SideStepRight))
                {
                    if (movementParams.ModifyInterpretedState)
                        InterpretedState.ApplyMotion(motion, movementParams);
                }
                else
                {
                    if (motion == (uint)MotionCommand.Dead)
                        PhysicsObj.RemoveLinkAnimations();

                    result = PhysicsObj.DoInterpretedMotion(motion, movementParams);

                    if (result == WeenieError.None)
                    {
                        WeenieError jumpErrorCode;

                        if (movementParams.DisableJumpDuringLink)
                            jumpErrorCode = WeenieError.YouCantJumpFromThisPosition;
                        else
                        {
                            jumpErrorCode = MotionAllowsJump(motion);

                            if (jumpErrorCode == WeenieError.None && (motion & (uint)CommandMask.Action) == 0)
                                jumpErrorCode = MotionAllowsJump(InterpretedState.ForwardCommand);
                        }

                        AddToQueue(movementParams.ContextId, motion, jumpErrorCode);

                        if (movementParams.ModifyInterpretedState)
                            InterpretedState.ApplyMotion(motion, movementParams);
                    }
                }
            }
            else
            {
                if ((motion & (uint)CommandMask.Action) != 0)
                    result = WeenieError.YouCantJumpWhileInTheAir;
                else
                {
                    if (movementParams.ModifyInterpretedState)
                        InterpretedState.ApplyMotion(motion, movementParams);

                    result = WeenieError.None;
                }
            }

            if (PhysicsObj.CurCell == null)
                PhysicsObj.RemoveLinkAnimations();

            return result;
        }

        public WeenieError DoMotion(uint motion, in MovementParameters movementParams)
        {
            var currentParams = ParametersToHandOn(movementParams);

            var currentMotion = motion;

            if (movementParams.CancelMoveTo)
                PhysicsObj.CancelMoveTo();

            if (movementParams.SetHoldKey)
                SetHoldKey(movementParams.HoldKeyToApply, movementParams.CancelMoveTo);

            AdjustMotion(ref currentMotion, ref currentParams.Speed, movementParams.HoldKeyToApply);

            if (InterpretedState.CurrentStyle != (uint)MotionCommand.NonCombat)
            {
                switch (motion)
                {
                    case (uint)MotionCommand.Crouch:
                        return WeenieError.CantCrouchInCombat;

                    case (uint)MotionCommand.Sitting:
                        return WeenieError.CantSitInCombat;

                    case (uint)MotionCommand.Sleeping:
                        return WeenieError.CantLieDownInCombat;
                }

                if ((motion & (uint)CommandMask.ChatEmote) != 0)
                    return WeenieError.CantChatEmoteInCombat;
            }

            if ((motion & (uint)CommandMask.Action) != 0)
            {
                if (InterpretedState.GetNumActions() >= 6)
                    return WeenieError.TooManyActions;
            }

            var result = DoInterpretedMotion(currentMotion, currentParams);

            if (result == WeenieError.None && movementParams.ModifyRawState)
                RawState.ApplyMotion(motion, movementParams);

            return result;
        }

        public void HandleExitWorld()
        {
            foreach (var pendingMotion in PendingMotions)
            {
                if ((pendingMotion.Motion & (uint)CommandMask.Action) != 0)
                {
                    PhysicsObj.UnstickFromObject();

                    InterpretedState.RemoveAction();
                    RawState.RemoveAction();
                }
            }

            PendingMotions.Clear();

            PhysicsObj.IsAnimating = false;
        }

        public void HitGround()
        {
            if (HasWeenie && !WeenieObj.IsCreature)
                return;

            if ((PhysicsObj.State & PhysicsState.Gravity) == 0)
                return;

            PhysicsObj.RemoveLinkAnimations();

            ApplyCurrentMovement(false, true);
        }

        public void LeaveGround()
        {
            if (HasWeenie && !WeenieObj.IsCreature)
                return;

            if ((PhysicsObj.State & PhysicsState.Gravity) == 0)
                return;

            var velocity = GetLeaveGroundVelocity();

            PhysicsObj.SetLocalVelocity(velocity, true);

            StandingLongJump = false;
            JumpExtent = 0;

            PhysicsObj.RemoveLinkAnimations();

            ApplyCurrentMovement(false, true);
        }

        /// <summary>
        /// The oldest pending motion has ended.
        /// </summary>
        public void MotionDone(bool success)
        {
            if (PendingMotions.Count == 0)
                return;

            var pendingMotion = PendingMotions.Peek();

            if ((pendingMotion.Motion & (uint)CommandMask.Action) != 0)
            {
                PhysicsObj.UnstickFromObject();

                InterpretedState.RemoveAction();
                RawState.RemoveAction();
            }

            // what the object was stuck to may have ended motions of its own accord
            if (PendingMotions.Count > 0)
            {
                PendingMotions.Dequeue();

                PhysicsObj.IsAnimating = PendingMotions.Count > 0;
            }
        }

        public WeenieError PerformMovement(in MovementStruct mvs)
        {
            WeenieError result;

            switch (mvs.Type)
            {
                case MovementType.RawCommand:
                    result = DoMotion(mvs.Motion, mvs.Params);
                    break;

                case MovementType.InterpretedCommand:
                    result = DoInterpretedMotion(mvs.Motion, mvs.Params);
                    break;

                case MovementType.StopRawCommand:
                    result = StopMotion(mvs.Motion, mvs.Params);
                    break;

                case MovementType.StopInterpretedCommand:
                    result = StopInterpretedMotion(mvs.Motion, mvs.Params);
                    break;

                case MovementType.StopCompletely:
                    result = StopCompletely();
                    break;

                default:
                    return WeenieError.GeneralMovementFailure;
            }

            PhysicsObj.CheckForCompletedMotions();

            return result;
        }

        public void ReportExhaustion()
        {
            if (!Initted)
                return;

            // retail: CMotionInterp::ReportExhaustion leaves a jump allowed.
            // A server's world forbids one until the motions that begin here are over, as today's server does.
            var allowJump = !PhysicsObj.World.IsServer;

            if (GoesByItsOwnMotions)
                ApplyRawMovement(false, allowJump);
            else
                ApplyInterpretedMovement(false, allowJump);
        }

        /// <summary>
        /// Holds the run key or lets go of it. A server's world only lets go of it, as today's server does:
        /// there <see cref="SetHoldRun"/> is the way to hold it.
        /// </summary>
        public void SetHoldKey(HoldKey key, bool cancelMoveTo)
        {
            // retail: CMotionInterp::SetHoldKey
            if (key == RawState.CurrentHoldKey)
                return;

            var letsGo = key == HoldKey.None && RawState.CurrentHoldKey == HoldKey.Run;
            var holds = key == HoldKey.Run && !PhysicsObj.World.IsServer;

            if (letsGo || holds)
            {
                RawState.CurrentHoldKey = key;

                ApplyCurrentMovement(cancelMoveTo, true);
            }
        }

        public void SetWeenieObject(WeenieObject weenie)
        {
            WeenieObj = weenie;

            ApplyCurrentMovement(true, true);
        }

        public WeenieError StopCompletely()
        {
            PhysicsObj.CancelMoveTo();

            var jump = MotionAllowsJump(InterpretedState.ForwardCommand);

            RawState.ForwardCommand = (uint)MotionCommand.Ready;
            RawState.ForwardSpeed = 1.0f;
            RawState.SideStepCommand = 0;
            RawState.TurnCommand = 0;

            InterpretedState.ForwardCommand = (uint)MotionCommand.Ready;
            InterpretedState.ForwardSpeed = 1.0f;
            InterpretedState.SideStepCommand = 0;
            InterpretedState.TurnCommand = 0;

            PhysicsObj.StopCompletelyInternal();

            AddToQueue(0, (uint)MotionCommand.Ready, jump);

            if (PhysicsObj.CurCell == null)
                PhysicsObj.RemoveLinkAnimations();

            return WeenieError.None;
        }

        public WeenieError StopInterpretedMotion(uint motion, in MovementParameters movementParams)
        {
            var result = WeenieError.None;

            if (ContactAllowsMove(motion))
            {
                if (StandingLongJump && (motion == (uint)MotionCommand.WalkForward || motion == (uint)MotionCommand.RunForward || motion == (uint)MotionCommand.SideStepRight))
                {
                    if (movementParams.ModifyInterpretedState)
                        InterpretedState.RemoveMotion(motion);
                }
                else
                {
                    result = PhysicsObj.StopInterpretedMotion(motion, movementParams);

                    if (result == WeenieError.None)
                    {
                        AddToQueue(movementParams.ContextId, (uint)MotionCommand.Ready, WeenieError.None);

                        if (movementParams.ModifyInterpretedState)
                            InterpretedState.RemoveMotion(motion);
                    }
                }
            }
            else
            {
                if (movementParams.ModifyInterpretedState)
                    InterpretedState.RemoveMotion(motion);
            }

            if (PhysicsObj.CurCell == null)
                PhysicsObj.RemoveLinkAnimations();

            return result;
        }

        public WeenieError StopMotion(uint motion, in MovementParameters movementParams)
        {
            if (movementParams.CancelMoveTo)
                PhysicsObj.CancelMoveTo();

            var currentMotion = motion;
            var currentParams = ParametersToHandOn(movementParams);

            AdjustMotion(ref currentMotion, ref currentParams.Speed, movementParams.HoldKeyToApply);

            var result = StopInterpretedMotion(currentMotion, currentParams);

            if (result == WeenieError.None && movementParams.ModifyRawState)
                RawState.RemoveMotion(motion);

            return result;
        }

        /// <summary>
        /// The parameters that <see cref="DoMotion"/> and <see cref="StopMotion"/> carry a motion out with.
        /// </summary>
        private MovementParameters ParametersToHandOn(in MovementParameters movementParams)
        {
            // retail: CMotionInterp::DoMotion and StopMotion hand on all of them
            if (!PhysicsObj.World.IsServer)
                return movementParams;

            // A server's world hands on some, as today's server does
            var some = new MovementParameters();

            some.CopySome(movementParams);

            return some;
        }

        public void AddToQueue(int contextId, uint motion, WeenieError jumpErrorCode)
        {
            PendingMotions.Enqueue(new MotionNode(contextId, motion, jumpErrorCode));

            PhysicsObj.IsAnimating = true;
        }

        /// <summary>
        /// Works a motion out for a creature: backwards, left and sidestep left become their opposites at a negative speed,
        /// and the run key makes a walk a run.
        /// </summary>
        public void AdjustMotion(ref uint motion, ref float speed, HoldKey holdKey)
        {
            if (HasWeenie && !WeenieObj.IsCreature)
                return;

            switch (motion)
            {
                case (uint)MotionCommand.RunForward:
                    return;

                case (uint)MotionCommand.WalkBackwards:
                    motion = (uint)MotionCommand.WalkForward;
                    speed *= -BackwardsFactor;
                    break;

                case (uint)MotionCommand.TurnLeft:
                    motion = (uint)MotionCommand.TurnRight;
                    speed *= -1.0f;
                    break;

                case (uint)MotionCommand.SideStepLeft:
                    motion = (uint)MotionCommand.SideStepRight;
                    speed *= -1.0f;
                    break;
            }

            if (motion == (uint)MotionCommand.SideStepRight)
                speed *= SidestepFactor * (WalkAnimSpeed / SidestepAnimSpeed);

            if (holdKey == HoldKey.Invalid)
                holdKey = RawState.CurrentHoldKey;

            if (holdKey == HoldKey.Run)
                ApplyRunToCommand(ref motion, ref speed);
        }

        // An object without a weenie counts as a creature that pays nothing for a jump, as one with a null weenie does in the retail client.
        private bool HasWeenie => !ReferenceEquals(WeenieObj, WeenieObject.None);

        // A client has the motions asked of one object only: its player, or an object the server knows nothing of.
        private bool IsTheClientsOwn => ReferenceEquals(PhysicsObj, PhysicsObj.World.PlayerObject) || !HasWeenie;

        /// <summary>
        /// Whether the object goes by the motions asked of it (the raw state), and not by the ones worked out or given by the server
        /// (the interpreted state).
        /// </summary>
        private bool GoesByItsOwnMotions
        {
            get
            {
                if (!PhysicsObj.LastMoveWasAutonomous)
                    return false;

                // ACE.Server's physics asks whether the object is a creature, where the retail client asks whether it is the player
                // (CWeenieObject::IsThePlayer).
                return PhysicsObj.World.IsServer ? !HasWeenie || WeenieObj.IsCreature : IsTheClientsOwn;
            }
        }

        public void ApplyCurrentMovement(bool cancelMoveTo, bool allowJump)
        {
            if (!Initted)
                return;

            if (GoesByItsOwnMotions)
                ApplyRawMovement(cancelMoveTo, allowJump);
            else
                ApplyInterpretedMovement(cancelMoveTo, allowJump);
        }

        public void ApplyInterpretedMovement(bool cancelMoveTo, bool allowJump)
        {
            var movementParams = new MovementParameters();

            movementParams.SetHoldKey = false;
            movementParams.ModifyInterpretedState = false;
            movementParams.CancelMoveTo = cancelMoveTo;
            movementParams.DisableJumpDuringLink = !allowJump;

            if (InterpretedState.ForwardCommand == (uint)MotionCommand.RunForward)
                MyRunRate = InterpretedState.ForwardSpeed;

            DoInterpretedMotion(InterpretedState.CurrentStyle, movementParams);

            if (ContactAllowsMove(InterpretedState.ForwardCommand))
            {
                if (!StandingLongJump)
                {
                    movementParams.Speed = InterpretedState.ForwardSpeed;
                    DoInterpretedMotion(InterpretedState.ForwardCommand, movementParams);

                    if (InterpretedState.SideStepCommand != 0)
                    {
                        movementParams.Speed = InterpretedState.SideStepSpeed;
                        DoInterpretedMotion(InterpretedState.SideStepCommand, movementParams);
                    }
                    else
                        StopInterpretedMotion((uint)MotionCommand.SideStepRight, movementParams);
                }
                else
                {
                    movementParams.Speed = 1.0f;
                    DoInterpretedMotion((uint)MotionCommand.Ready, movementParams);

                    StopInterpretedMotion((uint)MotionCommand.SideStepRight, movementParams);
                }
            }
            else
            {
                movementParams.Speed = 1.0f;
                DoInterpretedMotion((uint)MotionCommand.Falling, movementParams);
            }

            if (InterpretedState.TurnCommand != 0)
            {
                movementParams.Speed = InterpretedState.TurnSpeed;
                DoInterpretedMotion(InterpretedState.TurnCommand, movementParams);
            }
            else
            {
                var result = PhysicsObj.StopInterpretedMotion((uint)MotionCommand.TurnRight, movementParams);

                if (result == WeenieError.None)
                {
                    AddToQueue(movementParams.ContextId, (uint)MotionCommand.Ready, WeenieError.None);

                    if (movementParams.ModifyInterpretedState)
                        InterpretedState.RemoveMotion((uint)MotionCommand.TurnRight);
                }

                if (PhysicsObj.CurCell == null)
                    PhysicsObj.RemoveLinkAnimations();
            }
        }

        public void ApplyRawMovement(bool cancelMoveTo, bool allowJump)
        {
            InterpretedState.CurrentStyle = RawState.CurrentStyle;
            InterpretedState.ForwardCommand = RawState.ForwardCommand;
            InterpretedState.ForwardSpeed = RawState.ForwardSpeed;
            InterpretedState.SideStepCommand = RawState.SideStepCommand;
            InterpretedState.SideStepSpeed = RawState.SideStepSpeed;
            InterpretedState.TurnCommand = RawState.TurnCommand;
            InterpretedState.TurnSpeed = RawState.TurnSpeed;

            AdjustMotion(ref InterpretedState.ForwardCommand, ref InterpretedState.ForwardSpeed, RawState.ForwardHoldKey);
            AdjustMotion(ref InterpretedState.SideStepCommand, ref InterpretedState.SideStepSpeed, RawState.SideStepHoldKey);
            AdjustMotion(ref InterpretedState.TurnCommand, ref InterpretedState.TurnSpeed, RawState.TurnHoldKey);

            ApplyInterpretedMovement(cancelMoveTo, allowJump);
        }

        public void ApplyRunToCommand(ref uint motion, ref float speed)
        {
            float speedMod;
            var runFactor = 0.0f;

            if (WeenieObj.InqRunRate(ref runFactor))
                speedMod = runFactor;
            else
                speedMod = MyRunRate;

            switch (motion)
            {
                case (uint)MotionCommand.WalkForward:
                    if (speed > 0.0f)
                        motion = (uint)MotionCommand.RunForward;

                    speed *= speedMod;
                    break;

                case (uint)MotionCommand.TurnRight:
                    speed *= RunTurnFactor;
                    break;

                case (uint)MotionCommand.SideStepRight:
                    speed *= speedMod;

                    if (MaxSidestepAnimRate < Math.Abs(speed))
                    {
                        if (speed > 0.0f)
                            speed = MaxSidestepAnimRate * 1.0f;
                        else
                            speed = MaxSidestepAnimRate * -1.0f;
                    }
                    break;
            }
        }

        /// <summary>
        /// A jump is being charged.
        /// </summary>
        /// <returns>None, or why the object cannot jump.</returns>
        public WeenieError ChargeJump()
        {
            // retail: CMotionInterp::charge_jump. (ACE.Server's physics refused an object that falls, where the client refuses one that has
            // fallen, and let a sleeping one jump.)
            var error = JumpChargeIsAllowed();

            if (error == WeenieError.None && IsStandingStill())
                StandingLongJump = true;

            return error;
        }

        public bool ContactAllowsMove(uint motion)
        {
            if (motion == (uint)MotionCommand.Dead || motion == (uint)MotionCommand.Falling || motion >= (uint)MotionCommand.TurnRight && motion <= (uint)MotionCommand.TurnLeft)
                return true;

            if (HasWeenie && !WeenieObj.IsCreature)
                return true;

            if ((PhysicsObj.State & PhysicsState.Gravity) == 0)
                return true;

            if ((PhysicsObj.TransientState & TransientStateFlags.Contact) == 0)
                return false;

            return (PhysicsObj.TransientState & TransientStateFlags.OnWalkable) != 0;
        }

        /// <summary>
        /// Puts both states back to standing in peace, starts the motion table's default state, and lets the object fall if it stands on nothing.
        /// </summary>
        public void EnterDefaultState()
        {
            RawState = new RawMotionState();
            InterpretedState = new InterpretedMotionState();

            PhysicsObj.InitializeMotionTables();

            PendingMotions.Clear();

            AddToQueue(0, (uint)MotionCommand.Ready, WeenieError.None);

            Initted = true;

            LeaveGround();
        }

        public float GetAdjustedMaxSpeed()
        {
            var rate = 1.0f;

            if (!WeenieObj.InqRunRate(ref rate))
                rate = MyRunRate;

            if (InterpretedState.ForwardCommand == (uint)MotionCommand.RunForward)
                rate = InterpretedState.ForwardSpeed / CurrentSpeedFactor;

            return rate * 4.0f;
        }

        public float GetJumpVelocityZ()
        {
            if (JumpExtent < PhysicsGlobals.Epsilon)
                return 0.0f;

            var extent = JumpExtent;

            if (extent > 1.0f)
                extent = 1.0f;

            if (!HasWeenie)
                return 10.0f;

            if (WeenieObj.InqJumpVelocity(extent, out var velocityZ))
                return velocityZ;

            return 0.0f;
        }

        public Vector3 GetLeaveGroundVelocity()
        {
            var velocity = GetStateVelocity();

            velocity.Z = GetJumpVelocityZ();

            if (VectorExtensions.IsZero(velocity))
                velocity = PhysicsObj.Position.GlobalToLocalVec(PhysicsObj.Velocity);

            return velocity;
        }

        public float GetMaxSpeed()
        {
            var rate = 1.0f;

            if (!WeenieObj.InqRunRate(ref rate))
                rate = MyRunRate;

            return RunAnimSpeed * rate;
        }

        /// <summary>
        /// The velocity, in the object's own frame, that its walk, run and sidestep give it.
        /// </summary>
        public Vector3 GetStateVelocity()
        {
            var velocity = Vector3.Zero;

            if (InterpretedState.SideStepCommand == (uint)MotionCommand.SideStepRight)
                velocity.X = SidestepAnimSpeed * InterpretedState.SideStepSpeed;

            if (InterpretedState.ForwardCommand == (uint)MotionCommand.WalkForward)
                velocity.Y = WalkAnimSpeed * InterpretedState.ForwardSpeed;
            else if (InterpretedState.ForwardCommand == (uint)MotionCommand.RunForward)
                velocity.Y = RunAnimSpeed * InterpretedState.ForwardSpeed;

            var rate = MyRunRate;

            WeenieObj.InqRunRate(ref rate);

            var maxSpeed = RunAnimSpeed * rate;

            if (velocity.Length() > maxSpeed)
            {
                velocity = Vector3.Normalize(velocity);
                velocity *= maxSpeed;
            }

            return velocity;
        }

        public bool IsStandingStill()
        {
            const TransientStateFlags onGround = TransientStateFlags.Contact | TransientStateFlags.OnWalkable;

            return (PhysicsObj.TransientState & onGround) == onGround &&
                InterpretedState.ForwardCommand == (uint)MotionCommand.Ready &&
                InterpretedState.SideStepCommand == 0 &&
                InterpretedState.TurnCommand == 0;
        }

        public WeenieError Jump(float extent, int adjustStamina)
        {
            PhysicsObj.CancelMoveTo();

            var result = JumpIsAllowed(extent, adjustStamina);

            if (result == WeenieError.None)
            {
                JumpExtent = extent;

                PhysicsObj.SetOnWalkable(false);
            }
            else
                StandingLongJump = false;

            return result;
        }

        public WeenieError JumpChargeIsAllowed()
        {
            if (!WeenieObj.CanJump(JumpExtent))
                return WeenieError.CantJumpLoadedDown;

            var forward = InterpretedState.ForwardCommand;

            if (forward == (uint)MotionCommand.Fallen || forward >= (uint)MotionCommand.Crouch && forward <= (uint)MotionCommand.Sleeping)
                return WeenieError.YouCantJumpFromThisPosition;

            // retail: the last client (11.6096) added this one, here and in charge_jump. A server's world is left as today's server is.
            if (forward == (uint)MotionCommand.Sanctuary && !PhysicsObj.World.IsServer)
                return WeenieError.YouCantJumpFromThisPosition;

            return WeenieError.None;
        }

        public WeenieError JumpIsAllowed(float extent, int staminaCost)
        {
            const TransientStateFlags onGround = TransientStateFlags.Contact | TransientStateFlags.OnWalkable;

            if (HasWeenie && !WeenieObj.IsCreature || (PhysicsObj.State & PhysicsState.Gravity) == 0 || (PhysicsObj.TransientState & onGround) == onGround)
            {
                if (PhysicsObj.IsFullyConstrained())
                    return WeenieError.GeneralMovementFailure;

                // retail: CMotionInterp::jump_is_allowed. (ACE.Server's physics asked the motion only when two or more were pending.)
                if (PendingMotions.Count != 0 && PendingMotions.Peek().JumpErrorCode != 0)
                    return PendingMotions.Peek().JumpErrorCode;

                var jumpError = JumpChargeIsAllowed();

                if (jumpError == WeenieError.None)
                {
                    jumpError = MotionAllowsJump(InterpretedState.ForwardCommand);

                    if (jumpError == WeenieError.None && HasWeenie && WeenieObj.JumpStaminaCost(extent, staminaCost) == 0)
                        jumpError = WeenieError.GeneralMovementFailure;
                }

                return jumpError;
            }

            return WeenieError.YouCantJumpWhileInTheAir;
        }

        /// <summary>
        /// Whether a jump can begin from a motion.
        /// </summary>
        public WeenieError MotionAllowsJump(uint substate)
        {
            var refused = PhysicsObj.World.IsServer ? TodaysServerRefusesAJumpFrom(substate) : RetailRefusesAJumpFrom(substate);

            return refused ? WeenieError.YouCantJumpFromThisPosition : WeenieError.None;
        }

        // retail: CMotionInterp::motion_allows_jump of the last client (11.6096). The client of 2013 has neither Sanctuary nor the last line.
        private static bool RetailRefusesAJumpFrom(uint substate)
        {
            return substate == (uint)MotionCommand.Fallen || substate == (uint)MotionCommand.Sanctuary ||
                substate >= (uint)MotionCommand.Reload && substate <= (uint)MotionCommand.Pickup ||
                substate >= (uint)MotionCommand.AimLevel && substate <= (uint)MotionCommand.MagicPray ||
                substate >= (uint)MotionCommand.Crouch && substate <= (uint)MotionCommand.Sleeping ||
                substate >= (uint)MotionCommand.MagicPowerUp01 && substate <= (uint)MotionCommand.MagicPowerUp10 ||
                substate >= (uint)MotionCommand.MagicPowerUp01Purple && substate <= (uint)MotionCommand.MagicPowerUp10Purple ||
                substate == (uint)MotionCommand.WoahDuplicate2; // 0x1000019B, the last client's AI_TelegraphCast
        }

        // Today's server has Falling where retail has Fallen. Its purple power-ups go by the numbers of the client of 2013,
        // which are three lower than the last client's and this enum's: it takes three thrusts for them and leaves the last three out.
        private static bool TodaysServerRefusesAJumpFrom(uint substate)
        {
            return substate >= (uint)MotionCommand.Reload && substate <= (uint)MotionCommand.Pickup || substate >= (uint)MotionCommand.TripleThrustLow && substate <= (uint)MotionCommand.MagicPowerUp07Purple ||
                substate >= (uint)MotionCommand.MagicPowerUp01 && substate <= (uint)MotionCommand.MagicPowerUp10 || substate >= (uint)MotionCommand.Crouch && substate <= (uint)MotionCommand.Sleeping ||
                substate >= (uint)MotionCommand.AimLevel && substate <= (uint)MotionCommand.MagicPray || substate == (uint)MotionCommand.Falling;
        }

        public bool MotionsPending()
        {
            return PendingMotions.Count > 0;
        }

        /// <summary>
        /// Takes over a state that another side has worked out, and starts its motions and those of its actions that are new.
        /// </summary>
        public bool MoveToInterpretedState(InterpretedMotionState state)
        {
            RawState.CurrentStyle = state.CurrentStyle;

            PhysicsObj.CancelMoveTo();

            var allowJump = MotionAllowsJump(InterpretedState.ForwardCommand) == WeenieError.None;

            InterpretedState.CopyMovementFrom(state);

            ApplyCurrentMovement(true, allowJump);

            var movementParams = new MovementParameters();

            foreach (var action in state.Actions)
            {
                var currentStamp = action.Stamp & 0x7FFF;
                var serverStamp = ServerActionStamp & 0x7FFF;

                var deltaStamp = Math.Abs(currentStamp - serverStamp);

                var newer = deltaStamp <= 0x3FFF ? serverStamp < currentStamp : currentStamp < serverStamp;

                if (newer)
                {
                    // retail: of its own object a client does only what the server made it do, as it has done the rest already.
                    // (ACE.Server's physics has another rule here. No server is told what an object does, so it never ran.)
                    if (!action.Autonomous || !IsTheClientsOwn)
                    {
                        ServerActionStamp = action.Stamp;

                        movementParams.Speed = action.Speed;
                        movementParams.Autonomous = action.Autonomous;

                        DoInterpretedMotion(action.Action, movementParams);
                    }
                }
            }

            return true;
        }

        public void SetHoldRun(bool run, bool cancelMoveTo)
        {
            if (run == (RawState.CurrentHoldKey != HoldKey.Run))
            {
                RawState.CurrentHoldKey = run ? HoldKey.Run : HoldKey.None;

                ApplyCurrentMovement(cancelMoveTo, true);
            }
        }
    }
}
