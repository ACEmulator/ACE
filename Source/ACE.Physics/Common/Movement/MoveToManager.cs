using System;
using System.Collections.Generic;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Moves an object to a place or to another object, or turns it to one: it plans the turns and the walk,
    /// starts and stops their motions as the object gets on, and gives up when it gets nowhere.
    /// </summary>
    public sealed class MoveToManager
    {
        public readonly PhysicsObj PhysicsObj;

        public WeenieObject WeenieObj;

        public MovementType MovementType;

        public WorldPosition SoughtPosition;
        public WorldPosition CurrentTargetPosition;
        public WorldPosition StartingPosition;

        public MovementParameters MovementParams = new MovementParameters();

        public float PreviousHeading;
        public float PreviousDistance;
        public double PreviousDistanceTime;
        public float OriginalDistance;
        public double OriginalDistanceTime;
        public int FailProgressCount;

        public uint SoughtObjectId;
        public uint TopLevelObjectId;
        public float SoughtObjectRadius;
        public float SoughtObjectHeight;

        /// <summary>
        /// The walk or the turn that is being made for the step at the head of the plan.
        /// </summary>
        public uint CurrentCommand;

        /// <summary>
        /// The turn that corrects the heading during the walk.
        /// </summary>
        public uint AuxCommand;

        public bool MovingAway;

        /// <summary>
        /// Whether a move or a turn to an object has had the object's place and made its plan.
        /// </summary>
        public bool Initialized;

        /// <summary>
        /// The plan: the steps that are still to make, the current one first.
        /// </summary>
        public readonly List<MovementNode> PendingActions = new List<MovementNode>();

        /// <summary>
        /// Whether a turn starts while the object still animates.
        /// </summary>
        public bool AlwaysTurn;

        public MoveToManager(PhysicsObj obj, WeenieObject weenie)
        {
            PhysicsObj = obj;
            WeenieObj = weenie;

            InitializeLocalVars();
        }

        private double Now => PhysicsObj.World.CurrentTime;

        public void InitializeLocalVars()
        {
            MovementType = MovementType.Invalid;

            // retail: MoveToManager::InitializeLocalVariables clears the flags and sets both distances to the largest number.
            // A server's world clears the distance to the object and leaves those, as today's server does.
            if (PhysicsObj.World.IsServer)
                MovementParams.DistanceToObject = 0;
            else
            {
                MovementParams.Flags = 0;

                PreviousDistance = float.MaxValue;
                OriginalDistance = float.MaxValue;
            }

            MovementParams.ContextId = 0;

            PreviousDistanceTime = Now;
            OriginalDistanceTime = Now;

            PreviousHeading = 0.0f;

            FailProgressCount = 0;
            CurrentCommand = 0;
            AuxCommand = 0;
            MovingAway = false;
            Initialized = false;

            SoughtPosition = new WorldPosition(0, WorldFrame.Identity);
            CurrentTargetPosition = new WorldPosition(0, WorldFrame.Identity);

            SoughtObjectId = 0;
            TopLevelObjectId = 0;
            SoughtObjectRadius = 0;
            SoughtObjectHeight = 0;
        }

        public WeenieError PerformMovement(in MovementStruct mvs)
        {
            CancelMoveTo(WeenieError.ActionCancelled);

            PhysicsObj.UnstickFromObject();

            switch (mvs.Type)
            {
                case MovementType.MoveToObject:
                    MoveToObject(mvs.ObjectId, mvs.TopLevelId, mvs.Radius, mvs.Height, mvs.Params);
                    break;

                case MovementType.MoveToPosition:
                    MoveToPosition(mvs.Position, mvs.Params);
                    break;

                case MovementType.TurnToObject:
                    TurnToObject(mvs.ObjectId, mvs.TopLevelId, mvs.Params);
                    break;

                case MovementType.TurnToHeading:
                    TurnToHeading(mvs.Params);
                    break;
            }

            return WeenieError.None;
        }

        /// <summary>
        /// Starts to watch the object. The plan is made when its place is first told (<see cref="HandleUpdateTarget"/>).
        /// </summary>
        public void MoveToObject(uint objectId, uint topLevelId, float radius, float height, in MovementParameters movementParams)
        {
            PhysicsObj.StopCompletely(false);

            StartingPosition = PhysicsObj.Position;

            SoughtObjectId = objectId;
            SoughtObjectRadius = radius;
            SoughtObjectHeight = height;
            MovementType = MovementType.MoveToObject;
            TopLevelObjectId = topLevelId;

            MovementParams = movementParams;

            Initialized = false;

            if (PhysicsObj.Id != topLevelId)
            {
                PhysicsObj.SetTarget(0, TopLevelObjectId, 0.5f, 0.0f);
                return;
            }

            CleanUp();

            PhysicsObj.StopCompletely(false);
        }

        private void MoveToObjectInternal(in WorldPosition targetPosition, in WorldPosition interpolatedPosition)
        {
            SoughtPosition = interpolatedPosition;
            CurrentTargetPosition = targetPosition;

            var iHeading = PhysicsObj.Position.Heading(interpolatedPosition);
            var heading = iHeading - PhysicsObj.GetHeading();
            var dist = GetCurrentDistance();

            if (Math.Abs(heading) < PhysicsGlobals.Epsilon)
                heading = 0.0f;

            if (heading < -PhysicsGlobals.Epsilon)
                heading += 360.0f;

            var holdKey = HoldKey.Invalid;
            uint motionId = 0;
            var moveAway = false;

            MovementParams.GetCommand(dist, heading, ref motionId, ref holdKey, ref moveAway);

            if (motionId != 0)
            {
                AddTurnToHeadingNode(iHeading);
                AddMoveToPositionNode();
            }

            if (MovementParams.UseFinalHeading)
            {
                var dHeading = iHeading + MovementParams.DesiredHeading;

                if (dHeading >= 360.0f)
                    dHeading -= 360.0f;

                AddTurnToHeadingNode(dHeading);
            }

            Initialized = true;

            BeginNextNode();
        }

        public void MoveToPosition(in WorldPosition position, in MovementParameters movementParams)
        {
            PhysicsObj.StopCompletely(false);

            CurrentTargetPosition = position;
            SoughtObjectRadius = 0.0f;

            // measured with the parameters of the move before this one
            var distance = GetCurrentDistance();

            var headingDiff = PhysicsObj.Position.Heading(position) - PhysicsObj.GetHeading();

            if (Math.Abs(headingDiff) < PhysicsGlobals.Epsilon)
                headingDiff = 0.0f;

            if (headingDiff < -PhysicsGlobals.Epsilon)
                headingDiff += 360.0f;

            var holdKey = HoldKey.Invalid;
            uint command = 0;
            var moveAway = false;

            movementParams.GetCommand(distance, headingDiff, ref command, ref holdKey, ref moveAway);

            if (command != 0)
            {
                AddTurnToHeadingNode(PhysicsObj.Position.Heading(position));
                AddMoveToPositionNode();
            }

            // retail: MoveToManager::MoveToPosition asks the flag of this move.
            // A server's world asks the flag of the move before this one, as today's server does.
            var turnsAtTheEnd = PhysicsObj.World.IsServer ? MovementParams.UseFinalHeading : movementParams.UseFinalHeading;

            if (turnsAtTheEnd)
                AddTurnToHeadingNode(movementParams.DesiredHeading);

            SoughtPosition = position;
            StartingPosition = PhysicsObj.Position;

            MovementType = MovementType.MoveToPosition;

            MovementParams = movementParams;
            MovementParams.Sticky = false;

            BeginNextNode();
        }

        public void TurnToObject(uint objectId, uint topLevelId, in MovementParameters movementParams)
        {
            if (movementParams.StopCompletely)
                PhysicsObj.StopCompletely(false);

            MovementType = MovementType.TurnToObject;
            SoughtObjectId = objectId;

            CurrentTargetPosition.Frame.SetHeading(movementParams.DesiredHeading);

            TopLevelObjectId = topLevelId;

            MovementParams = movementParams;

            if (PhysicsObj.Id != topLevelId)
            {
                Initialized = false;

                PhysicsObj.SetTarget(0, topLevelId, 0.5f, 0.0f);
                return;
            }

            CleanUp();

            PhysicsObj.StopCompletely(false);
        }

        private void TurnToObjectInternal(in WorldPosition targetPosition)
        {
            CurrentTargetPosition = targetPosition;

            var targetHeading = PhysicsObj.Position.Heading(CurrentTargetPosition);
            var soughtHeading = SoughtPosition.Frame.GetHeading();
            var heading = (targetHeading + soughtHeading) % 360.0f;

            SoughtPosition.Frame.SetHeading(heading);

            PendingActions.Add(new MovementNode(MovementType.TurnToHeading, heading));

            Initialized = true;

            BeginNextNode();
        }

        public void TurnToHeading(in MovementParameters movementParams)
        {
            if (movementParams.StopCompletely)
                PhysicsObj.StopCompletely(false);

            MovementParams = movementParams;
            MovementParams.Sticky = false;

            SoughtPosition.Frame.SetHeading(movementParams.DesiredHeading);

            MovementType = MovementType.TurnToHeading;

            PendingActions.Add(new MovementNode(MovementType.TurnToHeading, movementParams.DesiredHeading));

            // retail: MoveToManager::TurnToHeading begins the turn here.
            // A server's world leaves it to the next update of an object on the ground, as today's server does.
            if (!PhysicsObj.World.IsServer)
                BeginNextNode();
        }

        private void AddMoveToPositionNode()
        {
            PendingActions.Add(new MovementNode(MovementType.MoveToPosition));
        }

        private void AddTurnToHeadingNode(float heading)
        {
            PendingActions.Add(new MovementNode(MovementType.TurnToHeading, heading));
        }

        /// <summary>
        /// Starts the step at the head of the plan. With none left the move is complete, and the object sticks to what it sought if that was asked for.
        /// </summary>
        public void BeginNextNode()
        {
            if (PendingActions.Count > 0)
            {
                switch (PendingActions[0].Type)
                {
                    case MovementType.MoveToPosition:
                        BeginMoveForward();
                        break;

                    case MovementType.TurnToHeading:
                        BeginTurnToHeading();
                        break;
                }
            }
            else
            {
                if (MovementParams.Sticky)
                {
                    var soughtObjectRadius = SoughtObjectRadius;
                    var soughtObjectHeight = SoughtObjectHeight;
                    var topLevelObjectId = TopLevelObjectId;

                    CleanUpAndCallWeenie(WeenieError.None);

                    PhysicsObj.GetPositionManager().StickTo(topLevelObjectId, soughtObjectRadius, soughtObjectHeight);
                }
                else
                    CleanUpAndCallWeenie(WeenieError.None);
            }
        }

        private void BeginMoveForward()
        {
            var dist = GetCurrentDistance();
            var heading = PhysicsObj.Position.Heading(CurrentTargetPosition) - PhysicsObj.GetHeading();

            if (Math.Abs(heading) < PhysicsGlobals.Epsilon)
                heading = 0.0f;

            if (heading < -PhysicsGlobals.Epsilon)
                heading += 360.0f;

            uint motion = 0;
            var moveAway = false;
            var holdKey = HoldKey.Invalid;

            MovementParams.GetCommand(dist, heading, ref motion, ref holdKey, ref moveAway);

            if (motion == 0)
            {
                RemovePendingActionsHead();
                BeginNextNode();
                return;
            }

            var movementParams = new MovementParameters();

            movementParams.HoldKeyToApply = holdKey;
            movementParams.CancelMoveTo = false;
            movementParams.Speed = MovementParams.Speed;

            var result = DoMotion(motion, ref movementParams);

            if (result != WeenieError.None)
            {
                CancelMoveTo(result);
                return;
            }

            CurrentCommand = motion;
            MovingAway = moveAway;

            MovementParams.HoldKeyToApply = holdKey;

            PreviousDistance = dist;
            PreviousDistanceTime = Now;

            OriginalDistance = dist;
            OriginalDistanceTime = Now;
        }

        private void HandleMoveToPosition()
        {
            var curPos = PhysicsObj.Position;

            // one for the whole call: starting and stopping a motion write its speed
            var movementParams = CreateMotionParams();

            if (!PhysicsObj.IsAnimating)
            {
                var heading = MovementParameters.GetDesiredHeading(CurrentCommand, MovingAway) + curPos.Heading(CurrentTargetPosition);

                if (heading >= 360.0f)
                    heading -= 360.0f;

                var diff = heading - PhysicsObj.GetHeading();

                if (Math.Abs(diff) < PhysicsGlobals.Epsilon)
                    diff = 0.0f;

                if (diff < -PhysicsGlobals.Epsilon)
                    diff += 360.0f;

                if (diff > 20.0f && diff < 340.0f)
                {
                    var motionId = diff >= 180.0f ? (uint)MotionCommand.TurnLeft : (uint)MotionCommand.TurnRight;

                    if (motionId != AuxCommand)
                    {
                        DoMotion(motionId, ref movementParams);

                        AuxCommand = motionId;
                    }
                }
                else if (AuxCommand != 0)
                {
                    // the server's own: at its update rate the turn would overshoot
                    if (PhysicsObj.World.IsServer)
                        PhysicsObj.SetHeading(heading, true);

                    StopAuxCommand(ref movementParams);
                }
            }
            else if (AuxCommand != 0)
                StopAuxCommand(ref movementParams);

            var dist = GetCurrentDistance();

            if (!CheckProgressMade(dist))
            {
                if (!PhysicsObj.IsInterpolating() && !PhysicsObj.IsAnimating)
                    FailProgressCount++;
            }
            else
            {
                // the server's own, for the low update rate of monsters
                var inRange = false;

                if (PhysicsObj.World.IsServer && !MovementParams.UseSpheres)
                {
                    if (dist < 1.0f && PreviousDistance < dist)
                        inRange = true;

                    PreviousDistance = dist;
                    PreviousDistanceTime = Now;
                }

                FailProgressCount = 0;

                if (MovingAway && dist >= MovementParams.MinDistance || !MovingAway && dist <= MovementParams.DistanceToObject || inRange)
                {
                    PendingActions.RemoveAt(0);

                    StopMotion(CurrentCommand, ref movementParams);

                    CurrentCommand = 0;

                    StopAuxCommand(ref movementParams);

                    BeginNextNode();
                }
                else
                {
                    if (StartingPosition.Distance(PhysicsObj.Position) > MovementParams.FailDistance)
                        CancelMoveTo(WeenieError.YouChargedTooFar);
                }
            }

            if (TopLevelObjectId != 0 && MovementType != MovementType.Invalid)
            {
                var velocity = PhysicsObj.GetVelocity();
                var velocityLength = velocity.Length();

                if (velocityLength > 0.1f)
                {
                    var time = dist / velocityLength;

                    if (Math.Abs(time - PhysicsObj.GetTargetQuantum()) > 1.0f)
                        PhysicsObj.SetTargetQuantum(time);
                }
            }
        }

        private MovementParameters CreateMotionParams()
        {
            var movementParams = new MovementParameters();

            movementParams.CancelMoveTo = false;
            movementParams.Speed = MovementParams.Speed;
            movementParams.HoldKeyToApply = MovementParams.HoldKeyToApply;

            return movementParams;
        }

        private void BeginTurnToHeading()
        {
            if (PhysicsObj.IsAnimating && !AlwaysTurn)
                return;

            var pendingAction = PendingActions[0];

            var headingDiff = HeadingDiff(pendingAction.Heading, PhysicsObj.GetHeading(), (uint)MotionCommand.TurnRight);

            uint motionId;

            if (headingDiff <= 180.0f)
            {
                if (headingDiff > PhysicsGlobals.Epsilon)
                    motionId = (uint)MotionCommand.TurnRight;
                else
                {
                    RemovePendingActionsHead();
                    BeginNextNode();
                    return;
                }
            }
            else
            {
                if (headingDiff + PhysicsGlobals.Epsilon <= 360.0f)
                    motionId = (uint)MotionCommand.TurnLeft;
                else
                {
                    RemovePendingActionsHead();
                    BeginNextNode();
                    return;
                }
            }

            var movementParams = new MovementParameters();

            movementParams.CancelMoveTo = false;
            movementParams.Speed = MovementParams.Speed;
            movementParams.HoldKeyToApply = MovementParams.HoldKeyToApply;

            var result = DoMotion(motionId, ref movementParams);

            if (result != WeenieError.None)
            {
                CancelMoveTo(result);
                return;
            }

            CurrentCommand = motionId;
            PreviousHeading = headingDiff;
        }

        private void HandleTurnToHeading()
        {
            if (CurrentCommand != (uint)MotionCommand.TurnRight && CurrentCommand != (uint)MotionCommand.TurnLeft)
            {
                BeginTurnToHeading();
                return;
            }

            var pendingAction = PendingActions[0];
            var heading = PhysicsObj.GetHeading();

            if (HeadingGreater(heading, pendingAction.Heading, CurrentCommand))
            {
                FailProgressCount = 0;

                PhysicsObj.SetHeading(pendingAction.Heading, true);

                RemovePendingActionsHead();

                var movementParams = new MovementParameters();

                movementParams.CancelMoveTo = false;
                movementParams.HoldKeyToApply = MovementParams.HoldKeyToApply;

                StopMotion(CurrentCommand, ref movementParams);

                CurrentCommand = 0;

                BeginNextNode();
                return;
            }

            var diff = HeadingDiff(heading, PreviousHeading, CurrentCommand);

            if (diff > PhysicsGlobals.Epsilon && diff < 180.0f)
            {
                FailProgressCount = 0;
                PreviousHeading = heading;
            }
            else
            {
                PreviousHeading = heading;

                if (!PhysicsObj.IsInterpolating() && !PhysicsObj.IsAnimating)
                    FailProgressCount++;
            }
        }

        /// <summary>
        /// The object that is watched has moved, or is gone.
        /// </summary>
        public void HandleUpdateTarget(in TargetInfo targetInfo)
        {
            if (TopLevelObjectId != targetInfo.ObjectId)
                return;

            if (Initialized)
            {
                if (targetInfo.Status == TargetStatus.OK)
                {
                    if (MovementType == MovementType.MoveToObject)
                    {
                        SoughtPosition = targetInfo.InterpolatedPosition;
                        CurrentTargetPosition = targetInfo.TargetPosition;

                        PreviousDistance = float.MaxValue;
                        PreviousDistanceTime = Now;

                        OriginalDistance = float.MaxValue;
                        OriginalDistanceTime = Now;
                    }
                }
                else
                    CancelMoveTo(WeenieError.ObjectGone);
            }
            else if (TopLevelObjectId == PhysicsObj.Id)
            {
                SoughtPosition = PhysicsObj.Position;
                CurrentTargetPosition = PhysicsObj.Position;

                CleanUpAndCallWeenie(WeenieError.None);
            }
            else if (targetInfo.Status == TargetStatus.OK)
            {
                if (MovementType == MovementType.MoveToObject)
                    MoveToObjectInternal(targetInfo.TargetPosition, targetInfo.InterpolatedPosition);
                else if (MovementType == MovementType.TurnToObject)
                    TurnToObjectInternal(targetInfo.TargetPosition);
            }
            else
                CancelMoveTo(WeenieError.NoObject);
        }

        /// <summary>
        /// Whether the object has come nearer, or gone further when it moves away, by at least a quarter of a metre a second:
        /// since the last check, and since the walk began. Checked once a second.
        /// </summary>
        public bool CheckProgressMade(float currDistance)
        {
            var deltaTime = Now - PreviousDistanceTime;

            if (deltaTime > 1.0f)
            {
                var diffDist = MovingAway ? currDistance - PreviousDistance : PreviousDistance - currDistance;

                if (diffDist / deltaTime < 0.25f)
                    return false;

                PreviousDistance = currDistance;
                PreviousDistanceTime = Now;

                var dOrigDist = MovingAway ? currDistance - OriginalDistance : OriginalDistance - currDistance;

                if (dOrigDist / (Now - OriginalDistanceTime) < 0.25f)
                    return false;
            }

            return true;
        }

        public void CancelMoveTo(WeenieError status)
        {
            if (MovementType == MovementType.Invalid)
                return;

            PendingActions.Clear();

            CleanUpAndCallWeenie(status);
        }

        /// <summary>
        /// Stops the walk and the turn, stops watching the object, and forgets the move. The plan stays.
        /// </summary>
        public void CleanUp()
        {
            var movementParams = new MovementParameters();

            movementParams.HoldKeyToApply = MovementParams.HoldKeyToApply;
            movementParams.CancelMoveTo = false;

            if (CurrentCommand != 0)
                StopMotion(CurrentCommand, ref movementParams);

            if (AuxCommand != 0)
                StopMotion(AuxCommand, ref movementParams);

            if (TopLevelObjectId != 0 && MovementType != MovementType.Invalid)
                PhysicsObj.ClearTarget();

            InitializeLocalVars();
        }

        private void CleanUpAndCallWeenie(WeenieError status)
        {
            CleanUp();

            PhysicsObj.StopCompletely(false);

            // the server's own: the retail client tells nobody
            if (PhysicsObj.World.IsServer)
                WeenieObj.OnMoveComplete(status);
        }

        /// <summary>
        /// The distance to the place sought: between the two objects' cylinders, or between their origins when the move does not use spheres.
        /// </summary>
        public float GetCurrentDistance()
        {
            if (!MovementParams.UseSpheres)
                return PhysicsObj.Position.Distance(CurrentTargetPosition);

            return (float)WorldPosition.CylinderDistance(PhysicsObj.GetRadius(), PhysicsObj.GetHeight(), PhysicsObj.Position,
                SoughtObjectRadius, SoughtObjectHeight, CurrentTargetPosition);
        }

        public void HitGround()
        {
            if (MovementType != MovementType.Invalid)
                BeginNextNode();
        }

        private void RemovePendingActionsHead()
        {
            if (PendingActions.Count > 0)
                PendingActions.RemoveAt(0);
        }

        public void SetWeenieObject(WeenieObject weenie)
        {
            WeenieObj = weenie;
        }

        /// <summary>
        /// Called on every update of an object that stands on something: carries the current step on.
        /// </summary>
        public void UseTime()
        {
            if ((PhysicsObj.TransientState & TransientStateFlags.Contact) == 0)
                return;

            if (PendingActions.Count == 0)
                return;

            var pendingAction = PendingActions[0];

            if (TopLevelObjectId == 0 || MovementType == MovementType.Invalid || Initialized)
            {
                switch (pendingAction.Type)
                {
                    case MovementType.MoveToPosition:
                        HandleMoveToPosition();
                        break;

                    case MovementType.TurnToHeading:
                        HandleTurnToHeading();
                        break;
                }
            }
        }

        private WeenieError DoMotion(uint motion, ref MovementParameters movementParams)
        {
            var minterp = PhysicsObj.GetMotionInterp();

            minterp.AdjustMotion(ref motion, ref movementParams.Speed, movementParams.HoldKeyToApply);

            return minterp.DoInterpretedMotion(motion, movementParams);
        }

        private WeenieError StopMotion(uint motion, ref MovementParameters movementParams)
        {
            var minterp = PhysicsObj.GetMotionInterp();

            minterp.AdjustMotion(ref motion, ref movementParams.Speed, movementParams.HoldKeyToApply);

            return minterp.StopInterpretedMotion(motion, movementParams);
        }

        /// <summary>
        /// The degrees from one heading to another, in the direction of the turn: clockwise for a turn right.
        /// </summary>
        public static float HeadingDiff(float h1, float h2, uint motion)
        {
            var result = h1 - h2;

            if (Math.Abs(result) < PhysicsGlobals.Epsilon)
                result = 0.0f;

            if (result < -PhysicsGlobals.Epsilon)
                result += 360.0f;

            if (result > PhysicsGlobals.Epsilon && motion != (uint)MotionCommand.TurnRight)
                result = 360.0f - result;

            return result;
        }

        /// <summary>
        /// Whether a turn has passed the heading it was to reach.
        /// </summary>
        public static bool HeadingGreater(float h1, float h2, uint motion)
        {
            var diff = Math.Abs(h1 - h2);

            float v1, v2;

            if (diff <= 180.0f)
            {
                v1 = h2;
                v2 = h1;
            }
            else
            {
                v1 = h1;
                v2 = h2;
            }

            var result = v2 > v1;

            if (motion != (uint)MotionCommand.TurnRight)
                result = !result;

            return result;
        }

        public bool IsMovingTo()
        {
            return MovementType != MovementType.Invalid;
        }

        private void StopAuxCommand(ref MovementParameters movementParams)
        {
            if (AuxCommand != 0)
            {
                StopMotion(AuxCommand, ref movementParams);

                AuxCommand = 0;
            }
        }
    }
}
