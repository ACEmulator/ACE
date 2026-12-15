using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A cell of the world: a square of land outdoors, or a room indoors.
    /// </summary>
    public abstract class ObjCell
    {
        public uint Id;
        public WaterType WaterType;
        public WorldPosition Pos = new WorldPosition(0, WorldFrame.Identity);

        /// <summary>
        /// The objects whose position is in this cell.
        /// </summary>
        public readonly List<PhysicsObj> ObjectList = new List<PhysicsObj>();

        /// <summary>
        /// The objects that reach into this cell, the ones in it included.
        /// </summary>
        public readonly List<ShadowObj> ShadowObjectList = new List<ShadowObj>();

        /// <summary>
        /// The object (a house) that decides who may enter, or 0.
        /// </summary>
        public uint RestrictionObj;

        public bool SeenOutside;
        public Landblock CurLandblock;

        private readonly ReaderWriterLockSlim cellLock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);

        public bool IsCellRestricted => RestrictionObj != 0;

        public PhysicsWorld World => CurLandblock.World;

        public void AddObject(PhysicsObj obj)
        {
            cellLock.EnterWriteLock();
            try
            {
                ObjectList.Add(obj);
            }
            finally
            {
                cellLock.ExitWriteLock();
            }
        }

        public void RemoveObject(PhysicsObj obj)
        {
            cellLock.EnterWriteLock();
            try
            {
                ObjectList.Remove(obj);
            }
            finally
            {
                cellLock.ExitWriteLock();
            }
        }

        public void AddShadowObject(ShadowObj shadowObj)
        {
            cellLock.EnterWriteLock();
            try
            {
                ShadowObjectList.Add(shadowObj);
                shadowObj.Cell = this;
            }
            finally
            {
                cellLock.ExitWriteLock();
            }
        }

        public void RemoveShadowObject(ShadowObj shadowObj)
        {
            cellLock.EnterWriteLock();
            try
            {
                ShadowObjectList.Remove(shadowObj);
                shadowObj.Cell = null;
            }
            finally
            {
                cellLock.ExitWriteLock();
            }
        }

        public abstract TransitionState FindCollisions(Transition transition);

        public abstract TransitionState FindEnvCollisions(Transition transition);

        public TransitionState FindObjCollisions(Transition transition)
        {
            cellLock.EnterReadLock();
            try
            {
                var path = transition.SpherePath;

                if (path.InsertType == InsertType.InitialPlacement)
                    return TransitionState.OK;

                var mover = transition.ObjectInfo.Object;

                for (var i = ShadowObjectList.Count - 1; i >= 0; i--)
                {
                    var obj = ShadowObjectList[i].PhysicsObj;

                    // objects are compared by id, so an object from the dat files (id 0) skips every other one
                    if (obj.Parent != null || obj.Id == mover.Id)
                        continue;

                    var state = obj.FindObjCollisions(transition);

                    if (state != TransitionState.OK)
                    {
                        if (path.InsertType == InsertType.Placement && (obj.State & PhysicsState.Ethereal) != 0)
                            continue;

                        return state;
                    }
                }

                return TransitionState.OK;
            }
            finally
            {
                cellLock.ExitReadLock();
            }
        }

        public PhysicsObj GetObject(uint id)
        {
            cellLock.EnterReadLock();
            try
            {
                foreach (var obj in ObjectList)
                {
                    if (obj != null && obj.Id == id)
                        return obj;
                }

                return null;
            }
            finally
            {
                cellLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Whether one of the other objects that reach into this cell collides with the object where it stands.
        /// </summary>
        public bool CheckCollisions(PhysicsObj obj)
        {
            cellLock.EnterReadLock();
            try
            {
                foreach (var shadowObj in ShadowObjectList)
                {
                    var other = shadowObj.PhysicsObj;

                    if (other.Parent == null && other.Id != obj.Id && other.CheckCollision(obj))
                        return true;
                }

                return false;
            }
            finally
            {
                cellLock.ExitReadLock();
            }
        }

        public TransitionState CheckEntryRestrictions(Transition transition)
        {
            var mover = transition.ObjectInfo.Object;

            if (!mover.IsPlayer || transition.CollisionInfo.VerifiedRestrictions || transition.SpherePath.BeginCell?.Id == Id)
                return TransitionState.OK;

            var weenie = mover.WeenieObj;

            if (weenie != null && RestrictionObj != 0 && !weenie.CanBypassMoveRestrictions)
            {
                var restrictionObj = mover.World.GetObject(RestrictionObj);

                if (restrictionObj?.WeenieObj == null)
                    return TransitionState.Collided;

                if (!restrictionObj.WeenieObj.CanMoveInto(weenie))
                {
                    HandleMoveRestriction(transition);
                    return TransitionState.Collided;
                }

                transition.CollisionInfo.VerifiedRestrictions = true;
            }

            return TransitionState.OK;
        }

        public abstract bool HandleMoveRestriction(Transition transition);

        /// <summary>
        /// Collects the cells that the spheres at a position reach into.
        /// The set is added to, never emptied: the cells of earlier calls stay in it.
        /// </summary>
        /// <returns>The cell that holds the centre of the first sphere, when wantCell is set.</returns>
        public static ObjCell FindCellList(PhysicsWorld world, in WorldPosition position, int numSphere, ReadOnlySpan<Sphere> spheres, CellArray cellArray, bool wantCell, SpherePath path)
        {
            cellArray.AddedOutside = false;

            var visibleCell = world.GetLandCell(position.Cell);

            if ((position.Cell & 0xFFFF) >= 0x100)
            {
                if (path != null)
                    path.HitsInteriorCell = true;

                cellArray.AddCell(position.Cell, visibleCell);
            }
            else
                LandCell.AddAllOutsideCells(world, position, numSphere, spheres, cellArray);

            ObjCell currCell = null;

            if (visibleCell != null && numSphere != 0)
            {
                for (var i = 0; i < cellArray.Cells.Count; i++)
                {
                    var cell = cellArray.GetCellAt(i);

                    if (cell == null)
                        continue;

                    cell.FindTransitCells(position, numSphere, spheres, cellArray, path);
                }

                if (wantCell)
                {
                    foreach (var cell in cellArray.Cells.Values)
                    {
                        if (cell == null)
                            continue;

                        var blockOffset = WorldPosition.GetBlockOffset(position.Cell, cell.Id);
                        var localPoint = spheres[0].Center - blockOffset;

                        if (cell.PointInCell(localPoint))
                        {
                            currCell = cell;

                            if ((cell.Id & 0xFFFF) >= 0x100)
                            {
                                if (path != null)
                                    path.HitsInteriorCell = true;

                                return currCell;
                            }
                        }
                    }
                }
            }

            if (!cellArray.LoadCells && (position.Cell & 0xFFFF) >= 0x100)
            {
                List<ObjCell> hiddenCells = null;

                foreach (var cell in cellArray.Cells.Values)
                {
                    if (cell == null)
                        continue;

                    if (visibleCell.Id == cell.Id)
                        continue;

                    if (!((EnvCell)visibleCell).HasVisibleCell(cell.Id))
                    {
                        hiddenCells ??= new List<ObjCell>();
                        hiddenCells.Add(cell);
                    }
                }

                if (hiddenCells != null)
                {
                    foreach (var cell in hiddenCells)
                        cellArray.RemoveCell(cell);
                }
            }

            return currCell;
        }

        /// <summary>
        /// Collects the cells that an object's cylinders reach into.
        /// </summary>
        public static void FindCellList(PhysicsWorld world, in WorldPosition position, ReadOnlySpan<CylSphere> cylSpheres, CellArray cellArray)
        {
            var numCylSphere = Math.Min(cylSpheres.Length, MaxCylSpheres);

            Span<Sphere> spheres = stackalloc Sphere[numCylSphere];

            for (var i = 0; i < numCylSphere; i++)
                spheres[i] = new Sphere(position.LocalToGlobal(cylSpheres[i].LowPoint), cylSpheres[i].Radius);

            FindCellList(world, position, numCylSphere, spheres, cellArray, false, null);
        }

        private const int MaxCylSpheres = 10;

        /// <summary>
        /// Collects the cells that a sphere, given in the object's space, reaches into.
        /// </summary>
        public static void FindCellList(PhysicsWorld world, in WorldPosition position, in Sphere sphere, CellArray cellArray)
        {
            var globalSphere = new Sphere(position.LocalToGlobal(sphere.Center), sphere.Radius);

            FindCellList(world, position, 1, new ReadOnlySpan<Sphere>(in globalSphere), cellArray, false, null);
        }

        /// <summary>
        /// Collects the cells that the spheres of a path reach into at its check position.
        /// </summary>
        public static ObjCell FindCellList(PhysicsWorld world, CellArray cellArray, bool wantCell, SpherePath path)
        {
            return FindCellList(world, path.CheckPos, path.NumSphere, new ReadOnlySpan<Sphere>(path.GlobalSphere, 0, path.NumSphere), cellArray, wantCell, path);
        }

        public abstract void FindTransitCells(PartArray parts, CellArray cellArray);

        public abstract void FindTransitCells(in WorldPosition position, int numSphere, ReadOnlySpan<Sphere> spheres, CellArray cellArray, SpherePath path);

        public WaterType GetBlockWaterType()
        {
            if (CurLandblock != null)
                return CurLandblock.WaterType;

            return WaterType.NotWater;
        }

        public float GetWaterDepth(Vector3 point)
        {
            if (WaterType == WaterType.NotWater)
                return 0.0f;

            if (WaterType == WaterType.EntirelyWater)
                return 0.89999998f;

            if (CurLandblock != null)
                return CurLandblock.CalcWaterDepth(Id, point);

            return 0.1f;
        }

        /// <param name="point">A point in the space of this cell's landblock.</param>
        public abstract bool PointInCell(Vector3 point);

        /// <summary>
        /// Makes the objects that reach into this cell forget it. The cell keeps its list.
        /// </summary>
        public void ReleaseShadowObjs()
        {
            foreach (var shadowObj in ShadowObjectList)
                shadowObj.PhysicsObj.ForgetShadow(Id);
        }

        /// <summary>
        /// Whether an object in this cell can see one in the other cell, by the cells alone.
        /// </summary>
        public bool IsVisible(ObjCell cell)
        {
            if (Id == cell.Id)
                return true;

            if ((Id & 0xFFFF) >= 0x100)
                return this is EnvCell envCell && envCell.IsVisibleIndoors(cell);

            if ((cell.Id & 0xFFFF) >= 0x100)
                return cell is EnvCell envCell && envCell.IsVisibleIndoors(this);

            return IsVisibleOutdoors(cell);
        }

        public bool IsVisibleOutdoors(ObjCell cell)
        {
            return LandDefs.GetBlockDist(Id, cell.Id) <= 1;
        }

        public void AddObjectListTo(List<PhysicsObj> target)
        {
            cellLock.EnterReadLock();
            try
            {
                target.AddRange(ObjectList);
            }
            finally
            {
                cellLock.ExitReadLock();
            }
        }

        public override string ToString()
        {
            return $"{Id:X8}";
        }
    }
}
