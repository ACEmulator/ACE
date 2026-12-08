using System;
using System.Collections.Generic;
using System.Numerics;
using ACE.Server.Physics.Common;

namespace ACE.Server.Physics.Animation
{
    public enum InsertType
    {
        Transition = 0x0,
        Placement = 0x1,
        InitialPlacement = 0x2,
    };
    public class SpherePath
    {
        public int NumSphere;                       // 0
        public List<Sphere> LocalSphere;            // 4
        public Vector3 LocalLowPoint;               // 8
        public List<Sphere> GlobalSphere;           // 12
        public Vector3 GlobalLowPoint;              // 16
        public List<Sphere> LocalSpaceSphere;       // 20
        public Vector3 LocalSpaceLowPoint;          // 24
        public List<Sphere> LocalSpaceCurrCenter;   // 28
        public List<Sphere> GlobalCurrCenter;       // 32
        public Position LocalSpacePos;              // 36
        public Vector3 LocalSpaceZ;                 // 40
        public ObjCell BeginCell;                   // 44
        public Position BeginPos;                   // 48
        public Position EndPos;                     // 52
        public ObjCell CurCell;                     // 56 
        public Position CurPos;                     // 60
        public Vector3 GlobalOffset;                // 64
        public bool StepUp;                         // 68
        public Vector3 StepUpNormal;                // 69
        public bool Collide;                        // 73
        public ObjCell CheckCell;                   // 77
        public Position CheckPos;                   // 81
        public InsertType InsertType;               // 85
        public bool StepDown;                       // 89
        public InsertType Backup;                   // 90
        public ObjCell BackupCell;                  // 94
        public Position BackupCheckPos;             // 98
        public bool ObstructionEthereal;            // 102
        public bool HitsInteriorCell;               // 103
        public bool BuildingCheck;                  // 104
        public float WalkableAllowance;             // 105
        public float WalkInterp;                    // 111 *
        public float StepDownAmt;                   // 107
        public Sphere WalkableCheckPos;             // 111
        public Polygon Walkable;                    // 115
        public bool CheckWalkable;                  // 119
        public Vector3 WalkableUp;                  // 120
        public Position WalkablePos;                // 124
        public float WalkableScale;                 // 128
        public bool CellArrayValid;                 // 132
        public bool NegStepUp;                      // 133
        public Vector3 NegCollisionNormal;          // 134
        public bool NegPolyHit;                     // 138
        public bool PlacementAllowsSliding;         // 139

        // A transition is pooled (Transition.Release), and these let it keep its small objects from one use to the next.
        // Nothing outside the path holds a reference to any of them: they are only read and copied from.
        private readonly Stack<Sphere> spareSpheres = new Stack<Sphere>();  // spheres the five lists are not using
        private readonly Position walkablePos = new Position();             // WalkablePos, when there is one
        private readonly Sphere walkCheckPos = new Sphere();                // CheckWalkables' copy
        private readonly Sphere[] workingCopies = { new Sphere(), new Sphere(), new Sphere(), new Sphere(), new Sphere(), new Sphere() };

        private readonly Stack<CylSphere> spareCylSpheres = new Stack<CylSphere>();

        /// <summary>
        /// A CylSphere for CylSphere.IntersectsSphere to fill. Give it back with ReleaseCylSphere.
        /// </summary>
        public CylSphere TakeCylSphere()
        {
            return spareCylSpheres.Count > 0 ? spareCylSpheres.Pop() : new CylSphere();
        }

        public void ReleaseCylSphere(CylSphere cylSphere)
        {
            spareCylSpheres.Push(cylSphere);
        }

        public SpherePath()
        {
            LocalSpacePos = new Position();
            CurPos = new Position();
            CheckPos = new Position();
            BackupCheckPos = new Position();
            WalkableCheckPos = new Sphere();
            //NumSphere = 2;

            LocalSphere = new List<Sphere>();
            GlobalSphere = new List<Sphere>();
            LocalSpaceSphere = new List<Sphere>();

            LocalSpaceCurrCenter = new List<Sphere>();
            GlobalCurrCenter = new List<Sphere>();

            Init();
        }

        public void Init()
        {
            PlacementAllowsSliding = true;
        }

        public void InitPath(ObjCell beginCell, Position beginPos, Position endPos)
        {
            BeginPos = beginPos;
            BeginCell = beginCell;
            EndPos = endPos;

            if (beginPos != null)
            {
                InsertType = InsertType.Transition;
                SetCurPos(beginPos);
            }
            else
            {
                InsertType = InsertType.Placement;
                SetCurPos(endPos);
            }

            CurCell = beginCell;
            CacheGlobalCurrCenter();
        }

        private void SetCurPos(Position position)
        {
            // CurPos can be CheckPos's object (Transition.ValidatePlacement). Then it gets its own again.
            // A null position still goes to the copy constructor, which reports it.
            if (position == null || ReferenceEquals(CurPos, CheckPos))
                CurPos = new Position(position);
            else
                CurPos.CopyFrom(position);
        }

        /// <summary>
        /// A sphere as new Sphere() makes it, from the spare ones when there is one
        /// </summary>
        private Sphere TakeSphere()
        {
            if (spareSpheres.Count == 0)
                return new Sphere();

            var sphere = spareSpheres.Pop();
            sphere.Center = default;
            sphere.Radius = 0;
            return sphere;
        }

        /// <summary>
        /// A copy of a sphere for BSPTree to adjust. Each place that needs one has its own slot (0 to 5), so none finds its copy in use,
        /// and the copy is good until that place asks again. Nothing keeps one.
        /// </summary>
        public Sphere WorkingCopy(int slot, Sphere sphere)
        {
            var copy = workingCopies[slot];
            copy.Center = sphere.Center;
            copy.Radius = sphere.Radius;
            return copy;
        }

        /// <summary>
        /// Empties the five sphere lists and keeps their spheres for the next use of this path
        /// </summary>
        public void ReleaseSpheres()
        {
            ReleaseSpheres(LocalSphere);
            ReleaseSpheres(GlobalSphere);
            ReleaseSpheres(LocalSpaceSphere);
            ReleaseSpheres(LocalSpaceCurrCenter);
            ReleaseSpheres(GlobalCurrCenter);
        }

        private void ReleaseSpheres(List<Sphere> spheres)
        {
            foreach (var sphere in spheres)
                spareSpheres.Push(sphere);

            spheres.Clear();
        }

        public void InitSphere(int numSphere, List<Sphere> spheres, float scale)
        {
            if (numSphere <= 2)
                NumSphere = numSphere;
            else
                NumSphere = 2;

            for (var i = 0; i < NumSphere; i++)
            {
                var sphere = TakeSphere();
                sphere.Center = spheres[i].Center * scale;
                sphere.Radius = spheres[i].Radius * scale;
                LocalSphere.Add(sphere);
            }

            // are these inited elsewhere,
            // or should they be created here?
            LocalLowPoint = LocalSphere[0].Center;
            LocalLowPoint.Z -= LocalSphere[0].Radius;
        }

        public void AddOffsetToCheckPos(Vector3 offset)
        {
            CellArrayValid = false;
            CheckPos.Frame.Origin += offset;
            CacheGlobalSphere(offset);
        }

        public void AddOffsetToCheckPos(Vector3 offset, float radius)
        {
            AddOffsetToCheckPos(offset);    // radius ignored?
        }

        public void AdjustCheckPos(uint cellID)
        {
            if ((cellID & 0xFFFF) < 0x100)
            {
                var offset = LandDefs.GetBlockOffset(cellID, CheckPos.ObjCellID);
                CacheGlobalSphere(offset);
                CheckPos.Frame.Origin += offset;
            }
            CheckPos.ObjCellID = cellID;
        }

        public void CacheGlobalCurrCenter()
        {
            while (GlobalCurrCenter.Count < NumSphere)
                GlobalCurrCenter.Add(TakeSphere());

            for (var i = 0; i < NumSphere; i++)
                GlobalCurrCenter[i].Center = CurPos.LocalToGlobal(LocalSphere[i].Center);
        }

        /// <summary>
        /// Converts the local sphere to global space
        /// relative to checkPos offset
        /// </summary>
        public void CacheGlobalSphere(Vector3? offset)
        {
            if (offset != null)
            {
                foreach (var globSphere in GlobalSphere)
                    globSphere.Center += offset.Value;

                GlobalLowPoint += offset.Value;
            }
            else
            {
                while (GlobalSphere.Count < NumSphere)
                    GlobalSphere.Add(TakeSphere());

                for (var i = 0; i < NumSphere; i++)
                {
                    GlobalSphere[i].Radius = LocalSphere[i].Radius;
                    GlobalSphere[i].Center = CheckPos.LocalToGlobal(LocalSphere[i].Center);
                }
                GlobalLowPoint = CheckPos.LocalToGlobal(LocalLowPoint);
            }
        }

        public void CacheLocalSpaceSphere(Position pos, float scaleZ)
        {
            var invScale = 1.0f / scaleZ;

            while (LocalSpaceCurrCenter.Count < NumSphere)
                LocalSpaceCurrCenter.Add(TakeSphere());

            while (LocalSpaceSphere.Count < NumSphere)
                LocalSpaceSphere.Add(TakeSphere());

            for (var i = 0; i < NumSphere; i++)
            {
                // pos = the cell location in global space
                // curpos = the current player position in global space
                // localsphere = the sphere relative to the player

                // localspacecurrcenter = curpos in local space
                // localspacesphere = checkpos in local space
                LocalSpaceCurrCenter[i].Center = pos.LocalToLocal(CurPos, LocalSphere[i].Center) * invScale;

                LocalSpaceSphere[i].Radius = LocalSphere[i].Radius * invScale;
                LocalSpaceSphere[i].Center = pos.LocalToLocal(CheckPos, LocalSphere[i].Center) * invScale;
            }
            LocalSpacePos.CopyFrom(pos);
            LocalSpaceZ = pos.GlobalToLocalVec(Vector3.UnitZ);
            LocalSpaceLowPoint = LocalSpaceSphere[0].Center - (LocalSpaceZ * LocalSpaceSphere[0].Radius);
        }

        public bool CheckWalkables()
        {
            if (Walkable == null) return true;

            walkCheckPos.Center = WalkableCheckPos.Center;
            walkCheckPos.Radius = WalkableCheckPos.Radius * 0.5f;
            return Walkable.check_walkable(walkCheckPos, WalkableUp);
        }

        public Vector3 GetCurPosCheckPosBlockOffset()
        {
            return LandDefs.GetBlockOffset(CurPos.ObjCellID, CheckPos.ObjCellID);
        }

        public Position GetWalkablePos()
        {
            return WalkablePos;
        }

        public bool IsWalkableAllowable(float zval)
        {
            return zval > WalkableAllowance;
        }

        public TransitionState PrecipiceSlide(Transition transition)
        {
            var collisions = transition.CollisionInfo;
            Vector3 collisionNormal = Vector3.Zero;
            var found = Walkable.find_crossed_edge(WalkableCheckPos, WalkableUp, ref collisionNormal);

            if (!found)
            {
                Walkable = null;
                return TransitionState.Collided;
            }

            Walkable = null;
            StepUp = false;
            collisionNormal = WalkablePos.Frame.LocalToGlobalVec(collisionNormal);

            var blockOffset = LandDefs.GetBlockOffset(CurPos.ObjCellID, CheckPos.ObjCellID);
            var offset = GlobalSphere[0].Center - GlobalCurrCenter[0].Center + blockOffset;

            if (Vector3.Dot(collisionNormal, offset) > 0.0f)
                collisionNormal *= -1.0f;

            return GlobalSphere[0].SlideSphere(transition, ref collisionNormal, GlobalCurrCenter[0].Center);
        }

        public void RestoreCheckPos()
        {
            if (ReferenceEquals(CheckPos, CurPos) || ReferenceEquals(CheckPos, BackupCheckPos))
                CheckPos = new Position(BackupCheckPos);
            else
                CheckPos.CopyFrom(BackupCheckPos);
            CheckCell = BackupCell;
            CellArrayValid = false;
            CacheGlobalSphere(null);
        }

        public void SaveCheckPos()
        {
            BackupCell = CheckCell;
            BackupCheckPos.CopyFrom(CheckPos);
        }

        public void SetCheckPos(Position position, ObjCell cell)
        {
            if (ReferenceEquals(CheckPos, CurPos) || ReferenceEquals(CheckPos, position))
                CheckPos = new Position(position);
            else
                CheckPos.CopyFrom(position);
            CheckCell = cell;
            CellArrayValid = false;
            CacheGlobalSphere(null);
        }

        public void SetCollide(Vector3 collisionNormal)
        {
            Collide = true;
            BackupCell = CheckCell;
            BackupCheckPos.CopyFrom(CheckPos);
            StepUpNormal = new Vector3(collisionNormal.X, collisionNormal.Y, collisionNormal.Z);
            WalkInterp = 1.0f;
        }

        public void SetNegPolyHit(bool stepUp, Vector3 collisionNormal)
        {
            NegStepUp = stepUp;
            NegPolyHit = true;
            NegCollisionNormal = -collisionNormal;
        }

        public void SetWalkable(Sphere sphere, Polygon poly, Vector3 zAxis, Position localPos, float scale)
        {
            SetWalkableCheckPos(sphere);
            Walkable = poly;
            WalkableUp = zAxis;
            // a null position still goes to the copy constructor, which reports it
            if (localPos == null)
                WalkablePos = new Position(localPos);
            else
            {
                walkablePos.CopyFrom(localPos);
                WalkablePos = walkablePos;
            }
            WalkableScale = scale;
        }

        public void SetWalkableCheckPos(Sphere sphere)
        {
            WalkableCheckPos.Center = sphere.Center;
            WalkableCheckPos.Radius = sphere.Radius;
        }

        public TransitionState StepUpSlide(Transition transition)
        {
            var collisions = transition.CollisionInfo;

            collisions.ContactPlaneValid = false;
            collisions.ContactPlaneIsWater = false;

            return GlobalSphere[0].SlideSphere(transition, ref StepUpNormal, GlobalCurrCenter[0].Center);
        }
    }
}
