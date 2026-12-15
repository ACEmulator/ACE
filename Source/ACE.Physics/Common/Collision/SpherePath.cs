using System;
using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The path of the one or two spheres that stand for a moving object in a transition: where the move began, where it is to end,
    /// the last place found good and the place being checked.
    /// </summary>
    public sealed class SpherePath
    {
        public const int MaxSpheres = 2;

        public int NumSphere;

        /// <summary>
        /// The spheres in the object's own space.
        /// </summary>
        public readonly Sphere[] LocalSphere = new Sphere[MaxSpheres];
        public Vector3 LocalLowPoint;

        /// <summary>
        /// The spheres at the place being checked, in the space of its landblock.
        /// </summary>
        public readonly Sphere[] GlobalSphere = new Sphere[MaxSpheres];
        public Vector3 GlobalLowPoint;

        /// <summary>
        /// The spheres at the place being checked, in the space of the thing they are checked against.
        /// </summary>
        public readonly Sphere[] LocalSpaceSphere = new Sphere[MaxSpheres];
        public Vector3 LocalSpaceLowPoint;

        /// <summary>
        /// The centers at the last good place, in the space of the thing they are checked against.
        /// </summary>
        public readonly Sphere[] LocalSpaceCurrCenter = new Sphere[MaxSpheres];

        /// <summary>
        /// The centers at the last good place, in the space of its landblock.
        /// </summary>
        public readonly Sphere[] GlobalCurrCenter = new Sphere[MaxSpheres];

        public WorldPosition LocalSpacePos = new WorldPosition(0, WorldFrame.Identity);
        public Vector3 LocalSpaceZ;

        public ObjCell BeginCell;

        /// <summary>
        /// Without a place to begin at, the transition places the object.
        /// </summary>
        public bool HasBeginPos;
        public WorldPosition BeginPos;
        public WorldPosition EndPos;

        public ObjCell CurCell;
        public Vector3 GlobalOffset;
        public bool StepUp;
        public Vector3 StepUpNormal;
        public bool Collide;
        public ObjCell CheckCell;
        public InsertType InsertType;
        public bool StepDown;
        public InsertType Backup;
        public ObjCell BackupCell;
        public WorldPosition BackupCheckPos = new WorldPosition(0, WorldFrame.Identity);
        public bool ObstructionEthereal;
        public bool HitsInteriorCell;
        public bool BuildingCheck;
        public float WalkableAllowance;
        public float WalkInterp;
        public float StepDownAmt;
        public Sphere WalkableCheckPos;
        public Polygon Walkable;
        public bool CheckWalkable;
        public Vector3 WalkableUp;
        public WorldPosition WalkablePos;
        public float WalkableScale;
        public bool CellArrayValid;
        public bool NegStepUp;
        public Vector3 NegCollisionNormal;
        public bool NegPolyHit;
        public bool PlacementAllowsSliding = true;

        private WorldPosition curPos = new WorldPosition(0, WorldFrame.Identity);
        private WorldPosition checkPos = new WorldPosition(0, WorldFrame.Identity);

        // A placement that fits makes the place being checked the last good place, and from then on the two are one place:
        // moving the one moves the other, until either is set anew. ACE.Server's physics behaves so, and its results depend on it.
        private bool curPosIsCheckPos;

        /// <summary>
        /// The place being checked.
        /// </summary>
        public ref WorldPosition CheckPos => ref checkPos;

        /// <summary>
        /// The last place found good.
        /// </summary>
        public ref WorldPosition CurPos
        {
            get
            {
                if (curPosIsCheckPos)
                    return ref checkPos;

                return ref curPos;
            }
        }

        public void InitPath(ObjCell beginCell, in WorldPosition beginPos, in WorldPosition endPos)
        {
            HasBeginPos = true;
            BeginPos = beginPos;
            BeginCell = beginCell;
            EndPos = endPos;

            InsertType = InsertType.Transition;
            SetCurPos(beginPos);

            CurCell = beginCell;
            CacheGlobalCurrCenter();
        }

        /// <summary>
        /// A path for placing the object at a position.
        /// </summary>
        public void InitPath(ObjCell beginCell, in WorldPosition endPos)
        {
            HasBeginPos = false;
            BeginPos = default;
            BeginCell = beginCell;
            EndPos = endPos;

            InsertType = InsertType.Placement;
            SetCurPos(endPos);

            CurCell = beginCell;
            CacheGlobalCurrCenter();
        }

        private void SetCurPos(WorldPosition position)
        {
            curPosIsCheckPos = false;
            curPos = position;
        }

        /// <summary>
        /// Makes the place being checked the last good place. The two stay one place until either is set anew.
        /// </summary>
        public void SetCurPosToCheckPos()
        {
            curPosIsCheckPos = true;
        }

        /// <summary>
        /// Makes the place being checked the last good place, as a copy.
        /// </summary>
        public void CopyCheckPosToCurPos()
        {
            curPosIsCheckPos = false;
            curPos = checkPos;
        }

        public void InitSphere(int numSphere, ReadOnlySpan<Sphere> spheres, float scale)
        {
            if (numSphere <= MaxSpheres)
                NumSphere = numSphere;
            else
                NumSphere = MaxSpheres;

            for (var i = 0; i < NumSphere; i++)
            {
                LocalSphere[i].Center = spheres[i].Center * scale;
                LocalSphere[i].Radius = spheres[i].Radius * scale;
            }

            LocalLowPoint = LocalSphere[0].Center;
            LocalLowPoint.Z -= LocalSphere[0].Radius;
        }

        public void AddOffsetToCheckPos(Vector3 offset)
        {
            CellArrayValid = false;
            checkPos.Frame.Origin += offset;
            CacheGlobalSphere(offset);
        }

        public void AdjustCheckPos(uint cellId)
        {
            if ((cellId & 0xFFFF) < 0x100)
            {
                var offset = WorldPosition.GetBlockOffset(cellId, checkPos.Cell);
                CacheGlobalSphere(offset);
                checkPos.Frame.Origin += offset;
            }

            checkPos.Cell = cellId;
        }

        public void CacheGlobalCurrCenter()
        {
            ref var from = ref CurPos;

            for (var i = 0; i < NumSphere; i++)
                GlobalCurrCenter[i].Center = from.LocalToGlobal(LocalSphere[i].Center);
        }

        /// <summary>
        /// Moves the spheres of the place being checked by an offset.
        /// </summary>
        public void CacheGlobalSphere(Vector3 offset)
        {
            for (var i = 0; i < NumSphere; i++)
                GlobalSphere[i].Center += offset;

            GlobalLowPoint += offset;
        }

        /// <summary>
        /// Works the spheres of the place being checked out anew.
        /// </summary>
        public void CacheGlobalSphere()
        {
            for (var i = 0; i < NumSphere; i++)
            {
                GlobalSphere[i].Radius = LocalSphere[i].Radius;
                GlobalSphere[i].Center = checkPos.LocalToGlobal(LocalSphere[i].Center);
            }

            GlobalLowPoint = checkPos.LocalToGlobal(LocalLowPoint);
        }

        /// <summary>
        /// Brings the spheres into the space of the thing at pos, of a thing scaled by scaleZ.
        /// </summary>
        public void CacheLocalSpaceSphere(in WorldPosition pos, float scaleZ)
        {
            var invScale = 1.0f / scaleZ;

            ref var from = ref CurPos;

            for (var i = 0; i < NumSphere; i++)
            {
                LocalSpaceCurrCenter[i].Center = pos.LocalToLocal(from, LocalSphere[i].Center) * invScale;

                LocalSpaceSphere[i].Radius = LocalSphere[i].Radius * invScale;
                LocalSpaceSphere[i].Center = pos.LocalToLocal(checkPos, LocalSphere[i].Center) * invScale;
            }

            LocalSpacePos = pos;
            LocalSpaceZ = pos.GlobalToLocalVec(Vector3.UnitZ);
            LocalSpaceLowPoint = LocalSpaceSphere[0].Center - (LocalSpaceZ * LocalSpaceSphere[0].Radius);
        }

        public bool CheckWalkables()
        {
            if (Walkable == null)
                return true;

            var sphere = new Sphere(WalkableCheckPos.Center, WalkableCheckPos.Radius * 0.5f);

            return Walkable.CheckWalkable(sphere, WalkableUp);
        }

        public Vector3 GetCurPosCheckPosBlockOffset()
        {
            return WorldPosition.GetBlockOffset(CurPos.Cell, checkPos.Cell);
        }

        public bool IsWalkableAllowable(float zval)
        {
            return zval > WalkableAllowance;
        }

        public TransitionState PrecipiceSlide(Transition transition)
        {
            var collisionNormal = Vector3.Zero;

            var found = Walkable.FindCrossedEdge(WalkableCheckPos, WalkableUp, ref collisionNormal);

            if (!found)
            {
                Walkable = null;
                return TransitionState.Collided;
            }

            Walkable = null;
            StepUp = false;

            collisionNormal = WalkablePos.Frame.LocalToGlobalVec(collisionNormal);

            var blockOffset = WorldPosition.GetBlockOffset(CurPos.Cell, checkPos.Cell);
            var offset = GlobalSphere[0].Center - GlobalCurrCenter[0].Center + blockOffset;

            if (Vector3.Dot(collisionNormal, offset) > 0.0f)
                collisionNormal *= -1.0f;

            return Sphere.SlideSphere(GlobalSphere[0], transition, ref collisionNormal, GlobalCurrCenter[0].Center);
        }

        public void RestoreCheckPos()
        {
            MaterializeCurPos();

            checkPos = BackupCheckPos;
            CheckCell = BackupCell;
            CellArrayValid = false;
            CacheGlobalSphere();
        }

        public void SaveCheckPos()
        {
            BackupCell = CheckCell;
            BackupCheckPos = checkPos;
        }

        public void SetCheckPos(WorldPosition position, ObjCell cell)
        {
            MaterializeCurPos();

            checkPos = position;
            CheckCell = cell;
            CellArrayValid = false;
            CacheGlobalSphere();
        }

        // The place being checked is about to be set anew: the last good place keeps what the two had in common.
        private void MaterializeCurPos()
        {
            if (!curPosIsCheckPos)
                return;

            curPos = checkPos;
            curPosIsCheckPos = false;
        }

        public void SetCollide(Vector3 collisionNormal)
        {
            Collide = true;
            BackupCell = CheckCell;
            BackupCheckPos = checkPos;
            StepUpNormal = collisionNormal;
            WalkInterp = 1.0f;
        }

        public void SetNegPolyHit(bool stepUp, Vector3 collisionNormal)
        {
            NegStepUp = stepUp;
            NegPolyHit = true;
            NegCollisionNormal = -collisionNormal;
        }

        public void SetWalkable(in Sphere sphere, Polygon poly, Vector3 zAxis, in WorldPosition localPos, float scale)
        {
            WalkableCheckPos = sphere;
            Walkable = poly;
            WalkableUp = zAxis;
            WalkablePos = localPos;
            WalkableScale = scale;
        }

        public void SetWalkableCheckPos(in Sphere sphere)
        {
            WalkableCheckPos = sphere;
        }

        public TransitionState StepUpSlide(Transition transition)
        {
            var collisions = transition.CollisionInfo;

            collisions.ContactPlaneValid = false;
            collisions.ContactPlaneIsWater = false;

            return Sphere.SlideSphere(GlobalSphere[0], transition, ref StepUpNormal, GlobalCurrCenter[0].Center);
        }

        public void Reset()
        {
            NumSphere = 0;

            Array.Clear(LocalSphere);
            Array.Clear(GlobalSphere);
            Array.Clear(LocalSpaceSphere);
            Array.Clear(LocalSpaceCurrCenter);
            Array.Clear(GlobalCurrCenter);

            LocalLowPoint = default;
            GlobalLowPoint = default;
            LocalSpaceLowPoint = default;
            LocalSpacePos = new WorldPosition(0, WorldFrame.Identity);
            LocalSpaceZ = default;
            BeginCell = null;
            HasBeginPos = false;
            BeginPos = default;
            EndPos = default;
            CurCell = null;

            curPosIsCheckPos = false;
            curPos = new WorldPosition(0, WorldFrame.Identity);
            checkPos = new WorldPosition(0, WorldFrame.Identity);
            BackupCheckPos = new WorldPosition(0, WorldFrame.Identity);

            GlobalOffset = default;
            StepUp = false;
            StepUpNormal = default;
            Collide = false;
            CheckCell = null;
            InsertType = 0;
            StepDown = false;
            Backup = 0;
            BackupCell = null;
            ObstructionEthereal = false;
            HitsInteriorCell = false;
            BuildingCheck = false;
            WalkableAllowance = 0;
            WalkInterp = 0;
            StepDownAmt = 0;
            WalkableCheckPos = default;
            Walkable = null;
            CheckWalkable = false;
            WalkableUp = default;
            WalkablePos = default;
            WalkableScale = 0;
            CellArrayValid = false;
            NegStepUp = false;
            NegCollisionNormal = default;
            NegPolyHit = false;
            PlacementAllowsSliding = true;
        }
    }
}
