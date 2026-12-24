using System;
using System.Collections.Generic;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

using Plane = System.Numerics.Plane;

namespace ACE.Physics.Common
{
    /// <summary>
    /// One move, or one placement, of an object through the world: the object's spheres are taken along the path in steps, and each step
    /// is checked against the cells it touches and the objects in them, sliding along and stepping over what is in the way.
    /// </summary>
    public sealed class Transition
    {
        private const int MaxSteps = 1000;

        // the height an object that is not on walkable ground steps up or down
        private const float SmallStepHeight = 0.039999999f;

        private const int MaxPooledPerThread = 4;

        [ThreadStatic]
        private static Stack<Transition> pool;

        public readonly ObjectInfo ObjectInfo = new ObjectInfo();
        public readonly SpherePath SpherePath = new SpherePath();
        public readonly CollisionInfo CollisionInfo = new CollisionInfo();
        public readonly CellArray CellArray = new CellArray();

        private Transition()
        {
        }

        /// <summary>
        /// A transition as new. Give it back with Release when its results have been read.
        /// </summary>
        public static Transition MakeTransition()
        {
            var transitions = pool;

            if (transitions != null && transitions.Count > 0)
                return transitions.Pop();

            return new Transition();
        }

        public static void Release(Transition transition)
        {
            if (transition == null)
                return;

            var transitions = pool ??= new Stack<Transition>();

            if (transitions.Count >= MaxPooledPerThread)
                return;

            transition.ObjectInfo.Reset();
            transition.CollisionInfo.Reset();
            transition.CellArray.Reset();
            transition.SpherePath.Reset();

            transitions.Push(transition);
        }

        public Vector3 AdjustOffset(Vector3 offset)
        {
            var checkSlide = false;
            var slidingAngle = Vector3.Dot(offset, CollisionInfo.SlidingNormal);

            if (CollisionInfo.SlidingNormalValid)
            {
                if (slidingAngle < 0.0f)
                    checkSlide = true;
                else
                    CollisionInfo.SlidingNormalValid = false;
            }

            if (!CollisionInfo.ContactPlaneValid)
            {
                if (checkSlide)
                    offset -= CollisionInfo.SlidingNormal * slidingAngle;

                return offset;
            }

            var collisionAngle = Vector3.Dot(offset, CollisionInfo.ContactPlane.Normal);
            var slideOffset = Vector3.Cross(CollisionInfo.ContactPlane.Normal, CollisionInfo.SlidingNormal);

            if (checkSlide)
            {
                if (VectorExtensions.NormalizeCheckSmall(ref slideOffset))
                    offset = Vector3.Zero;
                else
                    offset = Vector3.Dot(slideOffset, offset) * slideOffset;
            }
            else if (collisionAngle <= 0.0f)
                offset -= CollisionInfo.ContactPlane.Normal * collisionAngle;
            else
                CollisionInfo.ContactPlane.SnapToPlane(ref offset);

            if (CollisionInfo.ContactPlaneCellId == 0 || CollisionInfo.ContactPlaneIsWater)
                return offset;

            ref var globSphere = ref SpherePath.GlobalSphere[0];

            var blockOffset = WorldPosition.GetBlockOffset(SpherePath.CheckPos.Cell, CollisionInfo.ContactPlaneCellId);
            var dist = Vector3.Dot(globSphere.Center - blockOffset, CollisionInfo.ContactPlane.Normal) + CollisionInfo.ContactPlane.D;

            if (dist >= globSphere.Radius - PhysicsGlobals.Epsilon)
                return offset;

            var zDist = (globSphere.Radius - dist) / CollisionInfo.ContactPlane.Normal.Z;

            if (globSphere.Radius > Math.Abs(zDist))
            {
                var checkOffset = new Vector3(0, 0, zDist);
                SpherePath.AddOffsetToCheckPos(checkOffset);
            }

            return offset;
        }

        public void BuildCellArray()
        {
            SpherePath.CellArrayValid = true;
            SpherePath.HitsInteriorCell = false;

            ObjCell.FindCellList(ObjectInfo.Object.World, CellArray, false, SpherePath);
        }

        public void CalcNumSteps(out Vector3 offset, out Vector3 offsetPerStep, out int numSteps)
        {
            if (!SpherePath.HasBeginPos)
            {
                offset = Vector3.Zero;
                offsetPerStep = Vector3.Zero;
                numSteps = 1;
                return;
            }

            offset = SpherePath.BeginPos.GetOffset(SpherePath.EndPos);

            var dist = offset.Length();
            var step = dist / SpherePath.LocalSphere[0].Radius;

            if ((ObjectInfo.State & ObjectInfoState.IsViewer) == 0)
            {
                if (step > 1.0f)
                {
                    numSteps = (int)Math.Ceiling(step);
                    offsetPerStep = offset * (1.0f / numSteps);
                }
                else if (!offset.Equals(Vector3.Zero))
                {
                    offsetPerStep = offset;
                    numSteps = 1;
                }
                else
                {
                    offsetPerStep = Vector3.Zero;
                    numSteps = 0;
                }

                return;
            }

            if (dist <= PhysicsGlobals.Epsilon)
            {
                offsetPerStep = Vector3.Zero;
                numSteps = 0;
            }
            else
            {
                offsetPerStep = offset * (1.0f / step);
                numSteps = (int)Math.Floor(step) + 1;
            }
        }

        public bool CheckCollisions(PhysicsObj obj)
        {
            SpherePath.InsertType = InsertType.Placement;
            SpherePath.SetCheckPos(SpherePath.CurPos, SpherePath.CurCell);

            return obj.FindObjCollisions(this) != TransitionState.OK;
        }

        public TransitionState CheckOtherCells(ObjCell currCell)
        {
            var result = TransitionState.OK;

            SpherePath.CellArrayValid = true;
            SpherePath.HitsInteriorCell = false;

            var newCell = ObjCell.FindCellList(ObjectInfo.Object.World, CellArray, true, SpherePath);

            // a check of a cell can come back here and look for the cells again, so the set is walked by position
            for (var i = 0; i < CellArray.Cells.Count; i++)
            {
                var cell = CellArray.GetCellAt(i);

                if (cell == null || currCell != null && cell.Id == currCell.Id)
                    continue;

                var collides = cell.FindCollisions(this);

                switch (collides)
                {
                    case TransitionState.Slid:
                        CollisionInfo.ContactPlaneValid = false;
                        CollisionInfo.ContactPlaneIsWater = false;
                        return collides;

                    case TransitionState.Collided:
                    case TransitionState.Adjusted:
                        return collides;
                }
            }

            SpherePath.CheckCell = newCell;

            if (newCell != null)
            {
                SpherePath.AdjustCheckPos(newCell.Id);
                return result;
            }

            if (SpherePath.StepDown)
                return TransitionState.Collided;

            var checkPos = SpherePath.CheckPos;

            if ((checkPos.Cell & 0xFFFF) < 0x100)
                LandDefs.AdjustToOutside(ref checkPos);

            if (checkPos.Cell != 0)
            {
                SpherePath.AdjustCheckPos(checkPos.Cell);
                SpherePath.SetCheckPos(checkPos, null);

                SpherePath.CellArrayValid = true;

                return result;
            }

            return TransitionState.Collided;
        }

        public bool CheckWalkable(float zCheck)
        {
            if ((ObjectInfo.State & ObjectInfoState.OnWalkable) == 0 || SpherePath.CheckWalkables())
                return true;

            SpherePath.BackupCheckPos = SpherePath.CheckPos;
            SpherePath.BackupCell = SpherePath.CheckCell;

            var stepHeight = ObjectInfo.StepDownHeight;

            SpherePath.WalkableAllowance = zCheck;
            SpherePath.CheckWalkable = true;

            ref var globSphere = ref SpherePath.GlobalSphere[0];

            if (SpherePath.NumSphere < 2 && stepHeight > globSphere.Radius * 2)
                stepHeight = globSphere.Radius * 0.5f;

            if (stepHeight > globSphere.Radius * 2)
                stepHeight *= 0.5f;

            var offset = new Vector3(0, 0, -stepHeight);
            SpherePath.AddOffsetToCheckPos(offset);

            var transitionState = TransitionalInsert(1);

            SpherePath.CheckWalkable = false;
            SpherePath.SetCheckPos(SpherePath.BackupCheckPos, SpherePath.BackupCell);

            return transitionState != TransitionState.OK;
        }

        public TransitionState CliffSlide(Plane contactPlane)
        {
            var contactNormal = Vector3.Cross(contactPlane.Normal, CollisionInfo.LastKnownContactPlane.Normal);
            contactNormal.Z = 0.0f;

            var collideNormal = new Vector3(contactNormal.Z - contactNormal.Y, contactNormal.X - contactNormal.Z, 0);

            if (VectorExtensions.NormalizeCheckSmall(ref collideNormal))
                return TransitionState.OK;

            var blockOffset = WorldPosition.GetBlockOffset(SpherePath.CurPos.Cell, SpherePath.CheckPos.Cell);
            var offset = SpherePath.GlobalSphere[0].Center - SpherePath.GlobalCurrCenter[0].Center;
            var angle = Vector3.Dot(collideNormal, offset + blockOffset);

            if (angle <= 0.0f)
            {
                SpherePath.AddOffsetToCheckPos(collideNormal * angle);
                CollisionInfo.SetCollisionNormal(collideNormal);
            }
            else
            {
                SpherePath.AddOffsetToCheckPos(collideNormal * -angle);
                CollisionInfo.SetCollisionNormal(-collideNormal);
            }

            return TransitionState.Adjusted;
        }

        public bool EdgeSlide(ref TransitionState transitionState, float stepDownHeight, float zval)
        {
            if ((ObjectInfo.State & ObjectInfoState.OnWalkable) == 0 || (ObjectInfo.State & ObjectInfoState.EdgeSlide) == 0)
            {
                transitionState = SetEdgeSlide(true, true, TransitionState.OK);
                return true;
            }

            // retail: CTransition::edge_slide puts the checked position back first and slides from there. A client's world does that.
            // A server's world slides first, as today's server does: putting the position back afterwards undoes what the slide moved
            var slidesFirst = ObjectInfo.Object.World.IsServer;

            if (CollisionInfo.ContactPlaneValid && CollisionInfo.ContactPlane.Normal.Z < zval)
            {
                if (slidesFirst)
                {
                    transitionState = SetEdgeSlide(true, false, CliffSlide(CollisionInfo.ContactPlane));
                    return false;
                }

                SpherePath.Walkable = null;
                SpherePath.RestoreCheckPos();

                transitionState = CliffSlide(CollisionInfo.ContactPlane);

                CollisionInfo.ContactPlaneValid = false;
                CollisionInfo.ContactPlaneIsWater = false;

                return false;
            }

            if (SpherePath.Walkable != null)
            {
                if (slidesFirst)
                {
                    transitionState = SetEdgeSlide(false, false, SpherePath.PrecipiceSlide(this));
                    return transitionState == TransitionState.Collided;
                }

                SpherePath.RestoreCheckPos();

                CollisionInfo.ContactPlaneValid = false;
                CollisionInfo.ContactPlaneIsWater = false;

                transitionState = SpherePath.PrecipiceSlide(this);
                return transitionState == TransitionState.Collided;
            }

            if (CollisionInfo.ContactPlaneValid)
            {
                transitionState = SetEdgeSlide(true, true, TransitionState.OK);
                return true;
            }

            var offset = SpherePath.GlobalCurrCenter[0].Center - SpherePath.GlobalSphere[0].Center;
            SpherePath.AddOffsetToCheckPos(offset);

            StepDown(stepDownHeight, zval);

            CollisionInfo.ContactPlaneValid = false;
            CollisionInfo.ContactPlaneIsWater = false;
            SpherePath.RestoreCheckPos();

            if (SpherePath.Walkable != null)
            {
                SpherePath.CacheLocalSpaceSphere(SpherePath.WalkablePos, SpherePath.WalkableScale);
                SpherePath.SetWalkableCheckPos(SpherePath.LocalSpaceSphere[0]);

                transitionState = SpherePath.PrecipiceSlide(this);
                return transitionState == TransitionState.Collided;
            }
            else
            {
                SpherePath.Walkable = null;
                SpherePath.CellArrayValid = true;

                transitionState = TransitionState.Collided;
                return true;
            }
        }

        private TransitionState SetEdgeSlide(bool unwalkable, bool validCell, TransitionState transitionState)
        {
            if (unwalkable)
                SpherePath.Walkable = null;

            SpherePath.RestoreCheckPos();

            CollisionInfo.ContactPlaneValid = false;
            CollisionInfo.ContactPlaneIsWater = false;

            if (validCell)
                SpherePath.CellArrayValid = true;

            return transitionState;
        }

        /// <summary>
        /// Tries the place itself, and then places around it in widening rings.
        /// </summary>
        public bool FindPlacementPos()
        {
            SpherePath.SetCheckPos(SpherePath.CurPos, SpherePath.CurCell);

            CollisionInfo.SlidingNormalValid = false;
            CollisionInfo.ContactPlaneValid = false;
            CollisionInfo.ContactPlaneIsWater = false;

            var transitionState = TransitionalInsert(3);

            transitionState = ValidatePlacementTransition(transitionState);

            if (transitionState == TransitionState.OK)
                return true;

            if (!SpherePath.PlacementAllowsSliding)
                return false;

            var adjustDist = 4.0f;
            var adjustRad = adjustDist;
            var sphereRad = SpherePath.LocalSphere[0].Radius;

            var fakeSphere = false;

            if (sphereRad < 0.125f)
            {
                fakeSphere = true;
                adjustRad = 2.0f;
            }
            else if (sphereRad < 0.48f)
            {
                sphereRad = 0.48f;
            }

            var movementDelta = sphereRad;

            var fNumSteps = 4.0f / movementDelta;

            if (fakeSphere)
                fNumSteps *= 0.5f;

            if (fNumSteps <= 1.0f)
                return false;

            var numSteps = (int)Math.Ceiling(fNumSteps);
            var distPerStep = adjustRad / numSteps;
            var radiansPerStep = (float)(Math.PI * distPerStep / sphereRad);

            var totalDist = 0.0f;
            var totalRad = 0.0f;

            for (var i = 0; i < numSteps; i++)
            {
                totalDist += distPerStep;
                totalRad += radiansPerStep;

                var rad = (int)Math.Ceiling(totalRad);
                rad *= 2;

                var angle = 360.0f / rad;

                var frame = WorldFrame.Identity;

                for (var j = 0; j < rad; j++)
                {
                    SpherePath.SetCheckPos(SpherePath.CurPos, SpherePath.CurCell);
                    frame.SetHeading(angle * j);

                    var offset = frame.GetVectorHeading() * totalDist;
                    SpherePath.GlobalOffset = AdjustOffset(offset);

                    if (SpherePath.GlobalOffset.Length() >= PhysicsGlobals.Epsilon)
                    {
                        SpherePath.AddOffsetToCheckPos(SpherePath.GlobalOffset);

                        // AdjustOffset may have set them
                        CollisionInfo.SlidingNormalValid = false;
                        CollisionInfo.ContactPlaneValid = false;
                        CollisionInfo.ContactPlaneIsWater = false;

                        transitionState = TransitionalInsert(3);
                        transitionState = ValidatePlacementTransition(transitionState);

                        if (transitionState == TransitionState.OK)
                            return true;
                    }
                }
            }

            return false;
        }

        public bool FindPlacementPosition()
        {
            SpherePath.SetCheckPos(SpherePath.CurPos, SpherePath.CurCell);
            SpherePath.InsertType = InsertType.InitialPlacement;

            TransitionState transitionState;

            if (SpherePath.CheckCell != null)
            {
                transitionState = InsertIntoCell(SpherePath.CheckCell, 3);

                if (transitionState == TransitionState.OK)
                    transitionState = CheckOtherCells(SpherePath.CheckCell);
            }
            else
                transitionState = TransitionState.Collided;

            var result = ValidatePlacement(transitionState, true);

            if (result != TransitionState.OK)
                return false;

            SpherePath.InsertType = InsertType.Placement;

            if (!FindPlacementPos())
                return false;

            if (!ObjectInfo.StepDown)
            {
                result = ValidatePlacement(TransitionState.OK, true);
                return result == TransitionState.OK;
            }

            SpherePath.WalkableAllowance = PhysicsGlobals.LandingZ;
            SpherePath.SaveCheckPos();

            SpherePath.Backup = SpherePath.InsertType;
            SpherePath.InsertType = InsertType.Transition;

            ref var globSphere = ref SpherePath.GlobalSphere[0];
            var stepDownHeight = ObjectInfo.StepDownHeight;

            if (SpherePath.NumSphere < 2 && globSphere.Radius * 2 < stepDownHeight)
                stepDownHeight = globSphere.Radius * 0.5f;

            if (stepDownHeight <= globSphere.Radius * 2)
            {
                if (!StepDown(stepDownHeight, PhysicsGlobals.LandingZ))
                {
                    SpherePath.RestoreCheckPos();
                    CollisionInfo.ContactPlaneValid = false;
                    CollisionInfo.ContactPlaneIsWater = false;
                }
            }
            else
            {
                stepDownHeight *= 0.5f;

                if (!StepDown(stepDownHeight, PhysicsGlobals.LandingZ) && !StepDown(stepDownHeight, PhysicsGlobals.LandingZ))
                {
                    SpherePath.RestoreCheckPos();
                    CollisionInfo.ContactPlaneValid = false;
                    CollisionInfo.ContactPlaneIsWater = false;
                }
            }

            SpherePath.InsertType = SpherePath.Backup;
            SpherePath.Walkable = null;

            result = ValidatePlacement(TransitionState.OK, true);
            return result == TransitionState.OK;
        }

        public bool FindTransitionalPosition()
        {
            if (SpherePath.BeginCell == null)
                return false;

            var transitionState = TransitionState.OK;

            CalcNumSteps(out var offset, out var offsetPerStep, out var numSteps);

            if (numSteps > MaxSteps && !ObjectInfo.Object.IsSightObj)
                return false;

            if ((ObjectInfo.State & ObjectInfoState.FreeRotate) != 0)
                SpherePath.CurPos.Frame.SetRotate(SpherePath.EndPos.Frame.Orientation);

            SpherePath.SetCheckPos(SpherePath.CurPos, SpherePath.CurCell);

            if (numSteps <= 0)
            {
                if ((ObjectInfo.State & ObjectInfoState.FreeRotate) == 0)
                    SpherePath.CurPos.Frame.SetRotate(SpherePath.EndPos.Frame.Orientation);

                SpherePath.CellArrayValid = true;
                SpherePath.HitsInteriorCell = false;

                ObjCell.FindCellList(ObjectInfo.Object.World, CellArray, false, SpherePath);
                return true;
            }

            for (var step = 0; step < numSteps; step++)
            {
                if ((ObjectInfo.State & ObjectInfoState.IsViewer) != 0)
                {
                    var lastStep = numSteps - 1;

                    if (step == lastStep)
                    {
                        var offsetLen = offset.Length();

                        if (offsetLen > PhysicsGlobals.Epsilon)
                            offsetPerStep = offset * (offsetLen - SpherePath.LocalSphere[0].Radius * lastStep) / offsetLen;
                    }
                }

                SpherePath.GlobalOffset = AdjustOffset(offsetPerStep);

                if ((ObjectInfo.State & ObjectInfoState.IsViewer) == 0)
                {
                    if (SpherePath.GlobalOffset.LengthSquared() < PhysicsGlobals.Epsilon * PhysicsGlobals.Epsilon)
                        return step != 0 && transitionState == TransitionState.OK;
                }

                if ((ObjectInfo.State & ObjectInfoState.FreeRotate) == 0)
                {
                    var delta = (float)(step + 1) / numSteps;
                    SpherePath.CheckPos.Frame.InterpolateRotation(SpherePath.BeginPos.Frame, SpherePath.EndPos.Frame, delta);
                }

                CollisionInfo.SlidingNormalValid = false;
                CollisionInfo.ContactPlaneValid = false;
                CollisionInfo.ContactPlaneIsWater = false;

                if (SpherePath.InsertType != InsertType.Transition)
                {
                    var insert = TransitionalInsert(3);
                    transitionState = ValidatePlacementTransition(insert);

                    if (transitionState == TransitionState.OK)
                        return true;

                    if (!SpherePath.PlacementAllowsSliding)
                        return false;

                    SpherePath.AddOffsetToCheckPos(SpherePath.GlobalOffset);
                }
                else
                {
                    SpherePath.AddOffsetToCheckPos(SpherePath.GlobalOffset);

                    var transitionInsert = TransitionalInsert(3);
                    transitionState = ValidateTransition(transitionInsert);

                    if (CollisionInfo.FramesStationaryFall > 0)
                        break;
                }

                if (CollisionInfo.CollisionNormalValid && (ObjectInfo.State & ObjectInfoState.PathClipped) != 0)
                    break;
            }

            return transitionState == TransitionState.OK;
        }

        public bool FindValidPosition()
        {
            if (SpherePath.InsertType == InsertType.Transition)
                return FindTransitionalPosition();
            else
                return FindPlacementPosition();
        }

        public void InitContactPlane(uint cellId, Plane contactPlane, bool isWater)
        {
            InitLastKnownContactPlane(cellId, contactPlane, isWater);

            CollisionInfo.ContactPlaneValid = true;
            CollisionInfo.ContactPlane = contactPlane;
            CollisionInfo.ContactPlaneIsWater = isWater;
            CollisionInfo.ContactPlaneCellId = cellId;
        }

        public void InitLastKnownContactPlane(uint cellId, Plane contactPlane, bool isWater)
        {
            CollisionInfo.LastKnownContactPlaneValid = true;
            CollisionInfo.LastKnownContactPlane = contactPlane;
            CollisionInfo.LastKnownContactPlaneIsWater = isWater;
            CollisionInfo.LastKnownContactPlaneCellId = cellId;
        }

        public void InitObject(PhysicsObj obj, ObjectInfoState objectState)
        {
            ObjectInfo.Init(obj, objectState);
        }

        public void InitPath(ObjCell beginCell, in WorldPosition beginPos, in WorldPosition endPos)
        {
            SpherePath.InitPath(beginCell, beginPos, endPos);
        }

        /// <summary>
        /// A path for placing the object at a position.
        /// </summary>
        public void InitPath(ObjCell beginCell, in WorldPosition endPos)
        {
            SpherePath.InitPath(beginCell, endPos);
        }

        public void InitSlidingNormal(Vector3 normal)
        {
            CollisionInfo.SlidingNormalValid = true;
            CollisionInfo.SlidingNormal = normal;

            if (VectorExtensions.NormalizeCheckSmall(ref CollisionInfo.SlidingNormal))
                CollisionInfo.SlidingNormal = Vector3.Zero;
        }

        public void InitSphere(int numSphere, ReadOnlySpan<Sphere> spheres, float scale)
        {
            SpherePath.InitSphere(numSphere, spheres, scale);
        }

        public void InitSphere(int numSphere, in Sphere sphere, float scale)
        {
            SpherePath.InitSphere(numSphere, new ReadOnlySpan<Sphere>(in sphere), scale);
        }

        public TransitionState InsertIntoCell(ObjCell cell, int attempts)
        {
            if (cell == null)
                return TransitionState.Collided;

            var transitionState = TransitionState.OK;

            for (var i = 0; i < attempts; i++)
            {
                transitionState = cell.FindCollisions(this);

                switch (transitionState)
                {
                    case TransitionState.OK:
                    case TransitionState.Collided:
                        return transitionState;

                    case TransitionState.Slid:
                        CollisionInfo.ContactPlaneValid = false;
                        CollisionInfo.ContactPlaneIsWater = false;
                        break;
                }
            }

            return transitionState;
        }

        public TransitionState PlacementInsert()
        {
            if (SpherePath.CheckCell == null)
                return TransitionState.Collided;

            var checkCell = SpherePath.CheckCell;

            var transitState = InsertIntoCell(checkCell, 3);

            if (transitState == TransitionState.OK)
                transitState = CheckOtherCells(checkCell);

            return transitState;
        }

        public bool StepDown(float stepDownHeight, float zVal)
        {
            SpherePath.NegPolyHit = false;
            SpherePath.StepDown = true;

            SpherePath.StepDownAmt = stepDownHeight;
            SpherePath.WalkInterp = 1.0f;

            if (!SpherePath.StepUp)
            {
                SpherePath.CellArrayValid = false;

                var offset = new Vector3(0, 0, -stepDownHeight);

                SpherePath.CheckPos.Frame.Origin.Z -= stepDownHeight;
                SpherePath.CacheGlobalSphere(offset);
            }

            var transitionState = TransitionalInsert(5);
            SpherePath.StepDown = false;

            if (transitionState == TransitionState.OK && CollisionInfo.ContactPlaneValid && CollisionInfo.ContactPlane.Normal.Z >= zVal &&
                ((ObjectInfo.State & ObjectInfoState.EdgeSlide) == 0 || SpherePath.StepUp || CheckWalkable(zVal)))
            {
                SpherePath.Backup = SpherePath.InsertType;
                SpherePath.InsertType = InsertType.Placement;

                transitionState = TransitionalInsert(1);

                SpherePath.InsertType = SpherePath.Backup;

                return transitionState == TransitionState.OK;
            }

            return false;
        }

        public bool StepUp(Vector3 collisionNormal)
        {
            CollisionInfo.ContactPlaneValid = false;
            CollisionInfo.ContactPlaneIsWater = false;

            SpherePath.StepUp = true;
            SpherePath.StepUpNormal = collisionNormal;

            var stepDownHeight = SmallStepHeight;

            var zLandingValue = PhysicsGlobals.LandingZ;

            if ((ObjectInfo.State & ObjectInfoState.OnWalkable) != 0)
            {
                zLandingValue = ObjectInfo.GetWalkableZ();
                stepDownHeight = ObjectInfo.StepUpHeight;
            }

            SpherePath.WalkableAllowance = zLandingValue;
            SpherePath.BackupCell = SpherePath.CheckCell;
            SpherePath.BackupCheckPos = SpherePath.CheckPos;

            var stepDown = StepDown(stepDownHeight, zLandingValue);

            SpherePath.StepUp = false;
            SpherePath.Walkable = null;

            if (!stepDown)
                SpherePath.RestoreCheckPos();

            return stepDown;
        }

        public TransitionState TransitionalInsert(int attempts)
        {
            if (SpherePath.CheckCell == null)
                return TransitionState.OK;

            if (attempts <= 0)
                return TransitionState.Invalid;

            var transitState = TransitionState.Invalid;

            for (var i = 0; i < attempts; i++)
            {
                transitState = InsertIntoCell(SpherePath.CheckCell, attempts);

                switch (transitState)
                {
                    case TransitionState.OK:

                        transitState = CheckOtherCells(SpherePath.CheckCell);

                        if (transitState != TransitionState.OK)
                            SpherePath.NegPolyHit = false;

                        if (transitState == TransitionState.Collided)
                            return transitState;

                        break;

                    case TransitionState.Collided:
                        return transitState;

                    case TransitionState.Adjusted:
                        SpherePath.NegPolyHit = false;
                        break;

                    case TransitionState.Slid:
                        CollisionInfo.ContactPlaneValid = false;
                        CollisionInfo.ContactPlaneIsWater = false;
                        SpherePath.NegPolyHit = false;
                        break;
                }

                if (transitState == TransitionState.OK)
                {
                    if (!SpherePath.Collide)
                    {
                        if (SpherePath.NegPolyHit && !SpherePath.StepDown && !SpherePath.StepUp)
                        {
                            SpherePath.NegPolyHit = false;

                            if (SpherePath.NegStepUp)
                            {
                                if (!StepUp(SpherePath.NegCollisionNormal))
                                    transitState = SpherePath.StepUpSlide(this);
                            }
                            else
                                transitState = Sphere.SlideSphere(SpherePath.GlobalSphere[0], this, ref SpherePath.NegCollisionNormal, SpherePath.GlobalCurrCenter[0].Center);
                        }
                        else
                        {
                            if (CollisionInfo.ContactPlaneValid || (ObjectInfo.State & ObjectInfoState.Contact) == 0 ||
                                SpherePath.StepDown || SpherePath.CheckCell == null || !ObjectInfo.StepDown)
                            {
                                return TransitionState.OK;
                            }

                            var zVal = PhysicsGlobals.LandingZ;
                            var stepDownHeight = SmallStepHeight;

                            if ((ObjectInfo.State & ObjectInfoState.OnWalkable) != 0)
                            {
                                zVal = ObjectInfo.GetWalkableZ();
                                stepDownHeight = ObjectInfo.StepDownHeight;
                            }

                            SpherePath.WalkableAllowance = zVal;
                            SpherePath.SaveCheckPos();

                            var radsum = SpherePath.GlobalSphere[0].Radius * 2;

                            if (SpherePath.NumSphere < 2)
                            {
                                if (radsum < stepDownHeight)
                                    stepDownHeight = SpherePath.GlobalSphere[0].Radius * 0.5f;
                            }

                            if (radsum >= stepDownHeight)
                            {
                                if (StepDown(stepDownHeight, zVal))
                                {
                                    SpherePath.Walkable = null;
                                    return TransitionState.OK;
                                }
                            }
                            else
                            {
                                // two half steps
                                stepDownHeight *= 0.5f;

                                if (StepDown(stepDownHeight, zVal) || StepDown(stepDownHeight, zVal))
                                {
                                    SpherePath.Walkable = null;
                                    return TransitionState.OK;
                                }
                            }

                            if (EdgeSlide(ref transitState, stepDownHeight, zVal))
                                return transitState;
                        }
                    }
                    else
                    {
                        var reset = false;

                        SpherePath.Collide = false;

                        if (CollisionInfo.ContactPlaneValid && CheckWalkable(PhysicsGlobals.LandingZ))
                        {
                            SpherePath.Backup = SpherePath.InsertType;
                            SpherePath.InsertType = InsertType.Placement;

                            transitState = TransitionalInsert(attempts);

                            SpherePath.InsertType = SpherePath.Backup;

                            if (transitState != TransitionState.OK)
                            {
                                transitState = TransitionState.OK;
                                reset = true;
                            }
                        }
                        else
                            reset = true;

                        SpherePath.Walkable = null;

                        if (!reset)
                            return transitState;

                        SpherePath.RestoreCheckPos();

                        CollisionInfo.ContactPlaneValid = false;
                        CollisionInfo.ContactPlaneIsWater = false;

                        if (CollisionInfo.LastKnownContactPlaneValid)
                        {
                            CollisionInfo.LastKnownContactPlaneValid = false;
                            ObjectInfo.StopVelocity();
                        }
                        else
                            CollisionInfo.SetCollisionNormal(SpherePath.StepUpNormal);

                        return TransitionState.Collided;
                    }
                }
            }

            return transitState;
        }

        public TransitionState ValidatePlacement(TransitionState transitionState, bool adjust)
        {
            if (SpherePath.CheckCell == null)
                return TransitionState.Collided;

            switch (transitionState)
            {
                case TransitionState.OK:
                    SpherePath.SetCurPosToCheckPos();
                    SpherePath.CurCell = SpherePath.CheckCell;
                    SpherePath.CacheGlobalCurrCenter();
                    break;

                case TransitionState.Adjusted:
                case TransitionState.Slid:
                    if (adjust)
                        return ValidatePlacement(PlacementInsert(), false);
                    break;
            }

            return transitionState;
        }

        public TransitionState ValidatePlacementTransition(TransitionState transitionState)
        {
            if (SpherePath.CheckCell == null)
                return TransitionState.Collided;

            switch (transitionState)
            {
                case TransitionState.OK:
                    SpherePath.SetCurPosToCheckPos();
                    SpherePath.CurCell = SpherePath.CheckCell;
                    SpherePath.CacheGlobalCurrCenter();
                    break;

                case TransitionState.Collided:
                case TransitionState.Adjusted:
                case TransitionState.Slid:
                    if (SpherePath.PlacementAllowsSliding && ObjectInfo.TargetId == 0)
                        CollisionInfo.ForgetCollidedObjects();
                    break;
            }

            return transitionState;
        }

        public TransitionState ValidateTransition(TransitionState transitionState)
        {
            var moved = true;

            if (transitionState != TransitionState.OK || SpherePath.CheckPos.IsSamePlace(SpherePath.CurPos))
            {
                moved = false;

                if (transitionState != TransitionState.OK)
                {
                    if (transitionState != TransitionState.Invalid)
                    {
                        if (CollisionInfo.LastKnownContactPlaneValid)
                        {
                            ObjectInfo.StopVelocity();

                            var angle = Vector3.Dot(CollisionInfo.LastKnownContactPlane.Normal, SpherePath.GlobalCurrCenter[0].Center) + CollisionInfo.LastKnownContactPlane.D;

                            if (SpherePath.GlobalSphere[0].Radius + PhysicsGlobals.Epsilon > Math.Abs(angle))
                            {
                                CollisionInfo.SetContactPlane(CollisionInfo.LastKnownContactPlane, CollisionInfo.LastKnownContactPlaneIsWater);
                                CollisionInfo.ContactPlaneCellId = CollisionInfo.LastKnownContactPlaneCellId;

                                if ((ObjectInfo.State & ObjectInfoState.OnWalkable) != 0)
                                    moved = true;
                            }
                        }

                        if (!CollisionInfo.CollisionNormalValid)
                            CollisionInfo.SetCollisionNormal(Vector3.UnitZ);

                        SpherePath.SetCheckPos(SpherePath.CurPos, SpherePath.CurCell);
                        BuildCellArray();

                        transitionState = TransitionState.OK;
                    }
                }
                else
                    SetCurrentCheckPos();
            }
            else
                SetCurrentCheckPos();

            if (CollisionInfo.CollisionNormalValid)
                CollisionInfo.SetSlidingNormal(CollisionInfo.CollisionNormal);

            if ((ObjectInfo.State & ObjectInfoState.IsViewer) == 0)
            {
                if ((ObjectInfo.Object.State & PhysicsState.Gravity) != 0)
                {
                    if (!moved)
                    {
                        if (CollisionInfo.FramesStationaryFall > 0)
                        {
                            if (CollisionInfo.FramesStationaryFall > 1)
                            {
                                CollisionInfo.FramesStationaryFall = 3;

                                var contactPlane = new Plane(Vector3.UnitZ, SpherePath.GlobalSphere[0].Radius - SpherePath.GlobalSphere[0].Center.Z);

                                CollisionInfo.SetContactPlane(contactPlane, false);
                                CollisionInfo.ContactPlaneCellId = SpherePath.CheckPos.Cell;

                                if ((ObjectInfo.State & ObjectInfoState.Contact) == 0)
                                {
                                    CollisionInfo.SetCollisionNormal(contactPlane.Normal);
                                    CollisionInfo.CollidedWithEnvironment = true;
                                }
                            }
                            else
                                CollisionInfo.FramesStationaryFall = 2;
                        }
                        else
                            CollisionInfo.FramesStationaryFall = 1;
                    }
                    else
                        CollisionInfo.FramesStationaryFall = 0;
                }
            }

            CollisionInfo.LastKnownContactPlaneValid = CollisionInfo.ContactPlaneValid;

            if (CollisionInfo.ContactPlaneValid)
            {
                CollisionInfo.LastKnownContactPlane = CollisionInfo.ContactPlane;
                CollisionInfo.LastKnownContactPlaneCellId = CollisionInfo.ContactPlaneCellId;
                CollisionInfo.LastKnownContactPlaneIsWater = CollisionInfo.ContactPlaneIsWater;

                ObjectInfo.State |= ObjectInfoState.Contact;

                if (ObjectInfo.IsValidWalkable(CollisionInfo.ContactPlane.Normal))
                    ObjectInfo.State |= ObjectInfoState.OnWalkable;
                else
                    ObjectInfo.State &= ~ObjectInfoState.OnWalkable;
            }
            else
                ObjectInfo.State &= ~(ObjectInfoState.Contact | ObjectInfoState.OnWalkable);

            return transitionState;
        }

        public void SetCurrentCheckPos()
        {
            SpherePath.SetCurPosToCheckPos();
            SpherePath.CurCell = SpherePath.CheckCell;

            SpherePath.CacheGlobalCurrCenter();
            SpherePath.SetCheckPos(SpherePath.CurPos, SpherePath.CurCell);
        }
    }
}
