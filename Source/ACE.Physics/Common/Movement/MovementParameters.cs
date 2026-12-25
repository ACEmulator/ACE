using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// How a motion or a move to a place is to be made.<para />
    /// <c>new MovementParameters()</c> sets the defaults. <c>default</c> has none: no flag is set and every value is 0.
    /// </summary>
    public struct MovementParameters
    {
        public const float DefaultDistanceToObject = 0.6f;
        public const float DefaultFailDistance = float.MaxValue;
        public const float DefaultMinDistance = 0.0f;
        public const float DefaultSpeed = 1.0f;

        public const float DefaultWalkRunThreshold = 15.0f;

        public const MovementParams DefaultFlags =
            MovementParams.CanWalk | MovementParams.CanRun | MovementParams.CanSideStep | MovementParams.CanWalkBackwards |
            MovementParams.MoveTowards | MovementParams.UseSpheres | MovementParams.SetHoldKey |
            MovementParams.ModifyRawState | MovementParams.ModifyInterpretedState | MovementParams.CancelMoveTo | MovementParams.StopCompletely;

        // what CopySome takes over
        private const MovementParams SomeFlags = DefaultFlags | MovementParams.CanCharge;

        public MovementParams Flags;

        public float DistanceToObject;
        public float MinDistance;
        public float DesiredHeading;
        public float Speed;
        public float FailDistance;
        public float WalkRunThreshold;
        public int ContextId;
        public HoldKey HoldKeyToApply;
        public int ActionStamp;

        public MovementParameters()
        {
            Flags = DefaultFlags;

            DistanceToObject = DefaultDistanceToObject;
            FailDistance = DefaultFailDistance;
            MinDistance = DefaultMinDistance;
            Speed = DefaultSpeed;
            WalkRunThreshold = DefaultWalkRunThreshold;
            HoldKeyToApply = HoldKey.Invalid;
        }

        public bool CanWalk { readonly get => Has(MovementParams.CanWalk); set => Set(MovementParams.CanWalk, value); }
        public bool CanRun { readonly get => Has(MovementParams.CanRun); set => Set(MovementParams.CanRun, value); }
        public bool CanSidestep { readonly get => Has(MovementParams.CanSideStep); set => Set(MovementParams.CanSideStep, value); }
        public bool CanWalkBackwards { readonly get => Has(MovementParams.CanWalkBackwards); set => Set(MovementParams.CanWalkBackwards, value); }
        public bool CanCharge { readonly get => Has(MovementParams.CanCharge); set => Set(MovementParams.CanCharge, value); }
        public bool FailWalk { readonly get => Has(MovementParams.FailWalk); set => Set(MovementParams.FailWalk, value); }
        public bool UseFinalHeading { readonly get => Has(MovementParams.UseFinalHeading); set => Set(MovementParams.UseFinalHeading, value); }
        public bool Sticky { readonly get => Has(MovementParams.Sticky); set => Set(MovementParams.Sticky, value); }
        public bool MoveAway { readonly get => Has(MovementParams.MoveAway); set => Set(MovementParams.MoveAway, value); }
        public bool MoveTowards { readonly get => Has(MovementParams.MoveTowards); set => Set(MovementParams.MoveTowards, value); }
        public bool UseSpheres { readonly get => Has(MovementParams.UseSpheres); set => Set(MovementParams.UseSpheres, value); }
        public bool SetHoldKey { readonly get => Has(MovementParams.SetHoldKey); set => Set(MovementParams.SetHoldKey, value); }
        public bool Autonomous { readonly get => Has(MovementParams.Autonomous); set => Set(MovementParams.Autonomous, value); }
        public bool ModifyRawState { readonly get => Has(MovementParams.ModifyRawState); set => Set(MovementParams.ModifyRawState, value); }
        public bool ModifyInterpretedState { readonly get => Has(MovementParams.ModifyInterpretedState); set => Set(MovementParams.ModifyInterpretedState, value); }
        public bool CancelMoveTo { readonly get => Has(MovementParams.CancelMoveTo); set => Set(MovementParams.CancelMoveTo, value); }
        public bool StopCompletely { readonly get => Has(MovementParams.StopCompletely); set => Set(MovementParams.StopCompletely, value); }
        public bool DisableJumpDuringLink { readonly get => Has(MovementParams.DisableJumpDuringLink); set => Set(MovementParams.DisableJumpDuringLink, value); }

        private readonly bool Has(MovementParams flag)
        {
            return (Flags & flag) != 0;
        }

        private void Set(MovementParams flag, bool value)
        {
            if (value)
                Flags |= flag;
            else
                Flags &= ~flag;
        }

        /// <summary>
        /// Takes over what a motion needs. The fail-walk, final-heading, sticky, move-away, autonomous and no-jump flags stay as they are here,
        /// and so do the desired heading, the context and the action stamp.
        /// </summary>
        public void CopySome(in MovementParameters other)
        {
            Flags = (Flags & ~SomeFlags) | (other.Flags & SomeFlags);

            DistanceToObject = other.DistanceToObject;
            FailDistance = other.FailDistance;
            MinDistance = other.MinDistance;
            Speed = other.Speed;
            WalkRunThreshold = other.WalkRunThreshold;
            HoldKeyToApply = other.HoldKeyToApply;
        }

        /// <summary>
        /// The motion that brings an object at this distance where it is wanted: a walk forwards or backwards, or 0 when it is there.<para />
        /// The hold key makes it a run: always with <see cref="CanCharge"/>, or else while the object is further away than <see cref="WalkRunThreshold"/>.<para />
        /// retail: MovementParameters::get_command
        /// </summary>
        /// <param name="movingAway">Left as it is when no motion is needed.</param>
        public readonly void GetCommand(float dist, float heading, ref uint motion, ref HoldKey holdKey, ref bool movingAway)
        {
            if (MoveTowards || !MoveAway)
            {
                if (MoveAway)
                    TowardsAndAway(dist, heading, ref motion, ref movingAway);
                else
                {
                    if (dist > DistanceToObject)
                    {
                        motion = (uint)MotionCommand.WalkForward;
                        movingAway = false;
                    }
                    else
                        motion = 0;
                }
            }
            else
            {
                if (dist < MinDistance)
                {
                    motion = (uint)MotionCommand.WalkForward;
                    movingAway = true;
                }
                else
                    motion = 0;
            }

            if (CanCharge || CanRun && (!CanWalk || dist - DistanceToObject > WalkRunThreshold))
                holdKey = HoldKey.Run;
            else
                holdKey = HoldKey.None;
        }

        /// <summary>
        /// The heading, relative to the direction of the target, that the motion is made with.
        /// </summary>
        public static float GetDesiredHeading(uint motion, bool movingAway)
        {
            switch (motion)
            {
                case (uint)MotionCommand.RunForward:
                case (uint)MotionCommand.WalkForward:
                    return movingAway ? 180.0f : 0.0f;

                case (uint)MotionCommand.WalkBackwards:
                    return movingAway ? 0.0f : 180.0f;

                default:
                    return 0.0f;
            }
        }

        public readonly void TowardsAndAway(float dist, float heading, ref uint command, ref bool movingAway)
        {
            if (dist > DistanceToObject)
            {
                command = (uint)MotionCommand.WalkForward;
                movingAway = false;
            }
            else if (dist - MinDistance < PhysicsGlobals.Epsilon)
            {
                command = (uint)MotionCommand.WalkBackwards;
                movingAway = true;
            }
            else
                command = 0;
        }
    }
}
