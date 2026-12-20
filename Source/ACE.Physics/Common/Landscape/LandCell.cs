using System;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A cell of land: one of the 64 squares of a landblock, 24 by 24, made of two triangles.
    /// </summary>
    public sealed class LandCell : ObjCell
    {
        /// <summary>
        /// The two triangles of the terrain.
        /// </summary>
        public readonly Polygon[] Polygons = new Polygon[2];

        /// <summary>
        /// The building that stands on this cell, if any.
        /// </summary>
        public BuildingObj Building;

        public LandCell(Landblock landblock, uint id)
        {
            CurLandblock = landblock;
            Id = id;
            Pos.Cell = id;
        }

        public bool HasBuilding => Building != null;

        public override TransitionState FindCollisions(Transition transition)
        {
            var transitState = FindEnvCollisions(transition);

            if (transitState == TransitionState.OK)
            {
                if (Building != null)
                    transitState = Building.FindBuildingCollisions(transition);

                if (transitState == TransitionState.OK)
                    transitState = FindObjCollisions(transition);
            }

            return transitState;
        }

        public override TransitionState FindEnvCollisions(Transition transition)
        {
            var transitState = CheckEntryRestrictions(transition);

            if (transitState != TransitionState.OK)
                return transitState;

            var path = transition.SpherePath;

            var blockOffset = WorldPosition.GetBlockOffset(path.CheckPos.Cell, Id);
            var localPoint = path.GlobalLowPoint - blockOffset;

            var walkable = FindTerrainPoly(localPoint);

            if (walkable == null)
                return transitState;

            var objInfo = transition.ObjectInfo;

            if (GetBlockWaterType() == WaterType.EntirelyWater &&
                (objInfo.State & ObjectInfoState.IsViewer) == 0 && (objInfo.Object.State & PhysicsState.Missile) == 0)
            {
                return TransitionState.Collided;
            }

            var waterDepth = GetWaterDepth(localPoint);

            var checkPos = path.GlobalSphere[0];
            checkPos.Center -= WorldPosition.GetBlockOffset(path.CheckPos.Cell, Id);

            return objInfo.ValidateWalkable(checkPos, walkable.Plane, WaterType != WaterType.NotWater, waterDepth, transition, Id);
        }

        /// <summary>
        /// Adds the land cells that the spheres reach into: the one under each sphere and the neighbours it overlaps.
        /// </summary>
        public static void AddAllOutsideCells(PhysicsWorld world, in WorldPosition position, int numSphere, ReadOnlySpan<Sphere> spheres, CellArray cellArray)
        {
            if (cellArray.AddedOutside)
                return;

            cellArray.AddedOutside = true;

            if (numSphere != 0)
            {
                foreach (ref readonly var sphere in spheres)
                {
                    var cellPoint = position.Cell;
                    var center = sphere.Center;

                    if (!LandDefs.AdjustToOutside(ref cellPoint, ref center))
                        break;

                    var point = new Vector2();

                    point.X = center.X - (float)Math.Floor(center.X / 24.0f) * 24.0f;
                    point.Y = center.Y - (float)Math.Floor(center.Y / 24.0f) * 24.0f;

                    var minRad = sphere.Radius;
                    var maxRad = 24.0f - minRad;

                    var lcoord = LandDefs.GidToLcoord(cellPoint);

                    if (lcoord != null)
                    {
                        AddOutsideCell(world, cellArray, lcoord.Value.X, lcoord.Value.Y);
                        CheckAddCellBoundary(world, cellArray, point, lcoord.Value, minRad, maxRad);
                    }
                }
            }
            else
            {
                var adjusted = position;

                if (!LandDefs.AdjustToOutside(ref adjusted))
                    return;

                var lcoord = LandDefs.GidToLcoord(adjusted.Cell);

                if (lcoord != null)
                    AddOutsideCell(world, cellArray, lcoord.Value.X, lcoord.Value.Y);
            }
        }

        /// <summary>
        /// Adds the land cells that the bounding boxes of an object's parts reach into: those of one landblock,
        /// and in a client's world those of the landblocks around it that are held.
        /// </summary>
        /// <param name="id">A cell of the object's own landblock.</param>
        public static void AddAllOutsideCells(PhysicsWorld world, PartArray parts, CellArray cellArray, uint id)
        {
            if (cellArray.AddedOutside)
                return;

            cellArray.AddedOutside = true;

            var numParts = parts.NumParts;

            if (numParts == 0)
                return;

            var minX = 0;
            var minY = 0;
            var maxX = 0;
            var maxY = 0;

            for (var i = 0; i < numParts; i++)
            {
                var curPart = parts.Parts[i];

                var loc = curPart.Pos;

                if (!LandDefs.AdjustToOutside(ref loc))
                    continue;

                var lcoordOrNull = LandDefs.GidToLcoord(loc.Cell);

                if (lcoordOrNull == null)
                    continue;

                var lcoord = lcoordOrNull.Value;

                var lx = (int)(((loc.Cell & 0xFFFF) - 1) / 8);
                var ly = (int)(((loc.Cell & 0xFFFF) - 1) % 8);

                for (var j = 0; j < numParts; j++)
                {
                    var otherPart = parts.Parts[j];

                    if (otherPart == null)
                        continue;

                    var bbox = new BBox();
                    bbox.LocalToGlobal(otherPart.GetBoundingBox(), otherPart.Pos, loc);

                    var minCx = (int)Math.Floor(bbox.Min.X / 24.0f);
                    var minCy = (int)Math.Floor(bbox.Min.Y / 24.0f);
                    var maxCx = (int)Math.Floor(bbox.Max.X / 24.0f);
                    var maxCy = (int)Math.Floor(bbox.Max.Y / 24.0f);

                    minX = Math.Min(minCx - lx, minX);
                    minY = Math.Min(minCy - ly, minY);
                    maxX = Math.Max(maxCx - lx, maxX);
                    maxY = Math.Max(maxCy - ly, maxY);
                }

                AddCellBlock(world, minX + (int)lcoord.X, minY + (int)lcoord.Y, maxX + (int)lcoord.X, maxY + (int)lcoord.Y, cellArray, id);
            }
        }

        private static void AddCellBlock(PhysicsWorld world, int minX, int minY, int maxX, int maxY, CellArray cellArray, uint id)
        {
            for (var i = minX; i <= maxX; i++)
            {
                for (var j = minY; j <= maxY; j++)
                {
                    if (i < 0 || j < 0 || i >= LandDefs.LandLength || j >= LandDefs.LandLength)
                        continue;

                    var ui = (uint)i;
                    var uj = (uint)j;

                    var cellId = (((uj >> 3) | 32 * (ui & 0xFFFFFFF8)) << 16) | ((uj & 7) + 8 * (ui & 7) + 1);

                    ObjCell cell;

                    if (id >> 16 == cellId >> 16)
                        cell = world.GetLandCell(cellId);
                    else if (world.IsServer)
                    {
                        // a server's landblocks come and go one at a time, so its objects keep to their own
                        continue;
                    }
                    else
                    {
                        // retail: the cell of a landblock that is not held is added as missing. Asking for it the usual way would load the landblock
                        cell = world.FindLandblock(cellId)?.GetLandCell(cellId);
                    }

                    cellArray.AddCell(cellId, cell);
                }
            }
        }

        private static void AddOutsideCell(PhysicsWorld world, CellArray cellArray, float lcoordX, float lcoordY)
        {
            var x = (uint)lcoordX;
            var y = (uint)lcoordY;

            if (x < 2040 && y < 2040)
            {
                var cellId = (((y >> 3) | 32 * (x & 0xFFFFFFF8)) << 16) | ((y & 7) + 8 * (x & 7) + 1);

                var landCell = world.GetLandCell(cellId);

                if (landCell != null)
                    cellArray.AddCell(cellId, landCell);
            }
        }

        private static void CheckAddCellBoundary(PhysicsWorld world, CellArray cellArray, Vector2 point, Vector2 lcoord, float minRad, float maxRad)
        {
            float x = lcoord.X, y = lcoord.Y;

            if (point.X > maxRad)
            {
                AddOutsideCell(world, cellArray, x + 1, y);

                if (point.Y > maxRad)
                    AddOutsideCell(world, cellArray, x + 1, y + 1);

                if (point.Y < minRad)
                    AddOutsideCell(world, cellArray, x + 1, y - 1);
            }

            if (point.X < minRad)
            {
                AddOutsideCell(world, cellArray, x - 1, y);

                if (point.Y > maxRad)
                    AddOutsideCell(world, cellArray, x - 1, y + 1);

                if (point.Y < minRad)
                    AddOutsideCell(world, cellArray, x - 1, y - 1);
            }

            if (point.Y > maxRad)
                AddOutsideCell(world, cellArray, x, y + 1);

            if (point.Y < minRad)
                AddOutsideCell(world, cellArray, x, y - 1);
        }

        /// <summary>
        /// The triangle of the terrain under a point, or null when the point is outside the cell.
        /// </summary>
        public Polygon FindTerrainPoly(Vector3 origin)
        {
            for (var i = 0; i < 2; i++)
            {
                if (Polygons[i].PointInPoly2D(origin, Sidedness.Positive))
                    return Polygons[i];
            }

            return null;
        }

        public override void FindTransitCells(PartArray parts, CellArray cellArray)
        {
            AddAllOutsideCells(World, parts, cellArray, Id);

            if (Building != null)
                Building.FindBuildingTransitCells(parts, cellArray);
        }

        public override void FindTransitCells(in WorldPosition position, int numSphere, ReadOnlySpan<Sphere> spheres, CellArray cellArray, SpherePath path)
        {
            AddAllOutsideCells(World, position, numSphere, spheres, cellArray);

            if (Building != null)
                Building.FindBuildingTransitCells(position, numSphere, spheres, cellArray, path);
        }

        public override bool PointInCell(Vector3 point)
        {
            return FindTerrainPoly(point) != null;
        }

        /// <summary>
        /// Pushes a mover that may not enter back, away from the centre of the cell.
        /// </summary>
        public override bool HandleMoveRestriction(Transition transition)
        {
            var offset = Pos.GetOffset(transition.SpherePath.CurPos);

            if (offset.Y >= -LandDefs.HalfSquareLength)
            {
                if (offset.Y <= LandDefs.HalfSquareLength)
                {
                    offset.Y = 0;

                    if (offset.X < -LandDefs.HalfSquareLength)
                        offset.X = -1.0f;
                    else
                        offset.X = 1.0f;
                }
                else
                {
                    offset.X = 0;
                    offset.Y = 1.0f;
                }
            }
            else
            {
                offset.X = 0;
                offset.Y = -1.0f;
            }

            var normal = new Vector3(offset.X, offset.Y, 0);
            transition.CollisionInfo.SetCollisionNormal(normal);

            return true;
        }
    }
}
