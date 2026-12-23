using System;
using System.Collections.Generic;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// An indoor cell: a room of a building or of a dungeon, with portals to its neighbours.
    /// </summary>
    public sealed class EnvCell : ObjCell
    {
        public readonly EnvCellFlags Flags;
        public readonly uint EnvironmentId;
        public readonly uint CellStructureId;

        /// <summary>
        /// The room's geometry, in the cell's own space. Null when the dat names none.
        /// </summary>
        public readonly CellStruct CellStructure;

        public readonly List<CellPortal> Portals;

        /// <summary>
        /// The low halves of the ids of the cells that can be seen from this one.
        /// </summary>
        public readonly List<ushort> VisibleCellIds;

        public readonly List<Stab> StaticObjectStabs;

        /// <summary>
        /// The objects the dat places in this cell, once made.
        /// </summary>
        public List<PhysicsObj> StaticObjects;

        private readonly PhysicsWorld world;

        // the polygon of each portal, in the order of Portals
        private readonly Polygon[] portalPolygons;

        // the visible cells by the low half of their id; a cell the dat does not have is there as null
        private ushort[] visibleKeys = Array.Empty<ushort>();
        private EnvCell[] visibleCells = Array.Empty<EnvCell>();
        private int visibleCount;

        public EnvCell(PhysicsWorld world, Landblock landblock, DatLoader.FileTypes.EnvCell envCell)
        {
            this.world = world;
            CurLandblock = landblock;

            Flags = envCell.Flags;
            Id = envCell.Id;
            Pos = new WorldPosition(Id, envCell.Position.ToWorldFrame());
            Portals = envCell.CellPortals;
            StaticObjectStabs = envCell.StaticObjects;
            VisibleCellIds = envCell.VisibleCells;
            RestrictionObj = envCell.RestrictionObj;
            SeenOutside = envCell.SeenOutside;
            EnvironmentId = envCell.EnvironmentId;
            CellStructureId = envCell.CellStructure;

            CellStructure = world.Data.FindCellStruct(EnvironmentId, CellStructureId);

            portalPolygons = new Polygon[Portals.Count];

            if (CellStructure != null)
            {
                for (var i = 0; i < portalPolygons.Length; i++)
                    portalPolygons[i] = CellStructure.GetPolygon(Portals[i].PolygonId);
            }
        }

        public int VisibleCellCount => visibleCount;

        /// <summary>
        /// The visible cells that are loaded, in the order of the dat.
        /// </summary>
        public ReadOnlySpan<EnvCell> VisibleCells => new ReadOnlySpan<EnvCell>(visibleCells, 0, visibleCount);

        /// <summary>
        /// Loads the cells that can be seen from this one and makes the objects the dat places in it.
        /// The world calls it once the cell can be found, because the cells it loads look for this one.
        /// </summary>
        public void PostInit()
        {
            BuildVisibleCells();
            InitStaticObjects();
        }

        public override TransitionState FindEnvCollisions(Transition transition)
        {
            var transitState = CheckEntryRestrictions(transition);

            if (transitState != TransitionState.OK)
                return transitState;

            transition.SpherePath.ObstructionEthereal = false;

            if (CellStructure.PhysicsBsp != null)
            {
                transition.SpherePath.CacheLocalSpaceSphere(Pos, 1.0f);

                if (transition.SpherePath.InsertType == InsertType.InitialPlacement)
                    transitState = CellStructure.PhysicsBsp.PlacementInsert(transition);
                else
                    transitState = CellStructure.PhysicsBsp.FindCollisions(transition, 1.0f);

                if (transitState != TransitionState.OK && (transition.ObjectInfo.State & ObjectInfoState.Contact) == 0)
                    transition.CollisionInfo.CollidedWithEnvironment = true;
            }

            return transitState;
        }

        public override TransitionState FindCollisions(Transition transition)
        {
            var transitionState = FindEnvCollisions(transition);

            if (transitionState == TransitionState.OK)
                transitionState = FindObjCollisions(transition);

            return transitionState;
        }

        private void BuildVisibleCells()
        {
            visibleKeys = new ushort[VisibleCellIds.Count];
            visibleCells = new EnvCell[VisibleCellIds.Count];
            visibleCount = 0;

            foreach (var visibleCellId in VisibleCellIds)
            {
                if (Array.IndexOf(visibleKeys, visibleCellId, 0, visibleCount) >= 0)
                    continue;

                var cell = (EnvCell)world.GetLandCell(Id & 0xFFFF0000 | visibleCellId);

                visibleKeys[visibleCount] = visibleCellId;
                visibleCells[visibleCount] = cell;
                visibleCount++;
            }
        }

        /// <summary>
        /// A visible cell by the low half of its id, or null.
        /// </summary>
        public EnvCell GetVisible(uint cellId)
        {
            for (var i = 0; i < visibleCount; i++)
            {
                if (visibleKeys[i] == cellId)
                    return visibleCells[i];
            }

            return null;
        }

        /// <summary>
        /// Whether a cell with this low half of an id is on the list of visible cells, loaded or not.
        /// </summary>
        public bool IsOnVisibleList(uint cellId)
        {
            for (var i = 0; i < visibleCount; i++)
            {
                if (visibleKeys[i] == cellId)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a loaded visible cell has this full id.
        /// </summary>
        public bool HasVisibleCell(uint fullCellId)
        {
            for (var i = 0; i < visibleCount; i++)
            {
                var cell = visibleCells[i];

                if (cell != null && cell.Id == fullCellId)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Adds this cell when one of the spheres of a mover outside the building reaches into it.
        /// </summary>
        public void CheckBuildingTransit(ushort portalId, ReadOnlySpan<Sphere> spheres, CellArray cellArray, SpherePath path)
        {
            if (portalId == ushort.MaxValue)
                return;

            foreach (ref readonly var sphere in spheres)
            {
                var localSphere = new Sphere(Pos.Frame.GlobalToLocal(sphere.Center), sphere.Radius);

                if (CellStructure.SphereIntersectsCell(localSphere) == BoundingType.Outside)
                    continue;

                if (path != null)
                    path.HitsInteriorCell = true;

                cellArray.AddCell(Id, this);
            }
        }

        /// <summary>
        /// Adds this cell, and the cells beyond it, when a part of an object outside the building reaches into it.
        /// </summary>
        public void CheckBuildingTransit(int portalId, PartArray parts, CellArray cellArray)
        {
            if (portalId == ushort.MaxValue)
                return;

            var portal = Portals[portalId];
            var portalPoly = portalPolygons[portalId];

            foreach (var part in parts.Parts)
            {
                if (part == null)
                    continue;

                var boundingSphere = part.GfxObj.PhysicsSphere ?? part.GfxObj.DrawingSphere;

                if (boundingSphere == null)
                    continue;

                var center = Pos.LocalToLocal(part.Pos, boundingSphere.Value.Center);
                var rad = boundingSphere.Value.Radius + PhysicsGlobals.Epsilon;

                var diff = Vector3.Dot(center, portalPoly.Plane.Normal) + portalPoly.Plane.D;

                if (portal.PortalSide)
                {
                    if (diff > rad)
                        continue;
                }
                else
                {
                    if (diff < -rad)
                        continue;
                }

                var box = new BBox();
                box.LocalToLocal(part.GetBoundingBox(), part.Pos, Pos);

                var intersect = portalPoly.Plane.IntersectBox(box);

                if (intersect == Sidedness.Crossing || intersect == Sidedness.Positive && portal.PortalSide || intersect == Sidedness.Negative && !portal.PortalSide)
                {
                    if (!CellStructure.BoxIntersectsCell(box))
                        continue;

                    cellArray.AddCell(Id, this);
                    FindTransitCells(parts, cellArray);
                    return;
                }
            }
        }

        /// <summary>
        /// The cell that holds a point: this one, or one of its neighbours.
        /// </summary>
        /// <param name="searchCells">Whether to look in every visible cell, and not only behind this cell's portals.</param>
        public EnvCell FindVisibleChildCell(Vector3 origin, bool searchCells)
        {
            if (PointInCell(origin))
                return this;

            if (searchCells)
            {
                for (var i = 0; i < visibleCount; i++)
                {
                    var visibleCell = visibleCells[i];

                    if (visibleCell == null)
                        continue;

                    var envCell = GetVisible(visibleCell.Id & 0xFFFF);

                    if (envCell != null && envCell.PointInCell(origin))
                        return envCell;
                }
            }
            else
            {
                foreach (var portal in Portals)
                {
                    var envCell = GetVisible(portal.OtherCellId);

                    if (envCell != null && envCell.PointInCell(origin))
                        return envCell;
                }
            }

            return null;
        }

        public override void FindTransitCells(PartArray parts, CellArray cellArray)
        {
            var checkOutside = false;

            for (var p = 0; p < Portals.Count; p++)
            {
                var portal = Portals[p];
                var portalPoly = portalPolygons[p];

                foreach (var part in parts.Parts)
                {
                    if (part == null)
                        continue;

                    var sphere = part.GfxObj.PhysicsSphere ?? part.GfxObj.DrawingSphere;

                    if (sphere == null)
                        continue;

                    var center = Pos.LocalToLocal(part.Pos, sphere.Value.Center);
                    var rad = sphere.Value.Radius + PhysicsGlobals.Epsilon;

                    var dist = Vector3.Dot(center, portalPoly.Plane.Normal) + portalPoly.Plane.D;

                    if (portal.PortalSide)
                    {
                        if (dist < -rad)
                            continue;
                    }
                    else
                    {
                        if (dist > rad)
                            continue;
                    }

                    var bbox = part.GetBoundingBox();

                    var box = new BBox();
                    box.LocalToLocal(bbox, part.Pos, Pos);

                    var sidedness = portalPoly.Plane.IntersectBox(box);

                    if (sidedness == Sidedness.Positive && !portal.PortalSide || sidedness == Sidedness.Negative && portal.PortalSide)
                        continue;

                    if (portal.OtherCellId == ushort.MaxValue)
                    {
                        checkOutside = true;
                        break;
                    }

                    var otherCell = GetVisible(portal.OtherCellId);

                    if (otherCell == null)
                    {
                        cellArray.AddCell(portal.OtherCellId, null);
                        break;
                    }

                    var cellBox = new BBox();
                    cellBox.LocalToLocal(bbox, part.Pos, otherCell.Pos);

                    if (otherCell.CellStructure.BoxIntersectsCell(cellBox))
                    {
                        cellArray.AddCell(otherCell.Id, otherCell);
                        break;
                    }
                }
            }

            if (checkOutside)
                LandCell.AddAllOutsideCells(world, parts, cellArray, Id);
        }

        public override void FindTransitCells(in WorldPosition position, int numSphere, ReadOnlySpan<Sphere> spheres, CellArray cellArray, SpherePath path)
        {
            var checkOutside = false;

            for (var p = 0; p < Portals.Count; p++)
            {
                var portal = Portals[p];
                var portalPoly = portalPolygons[p];

                if (portal.OtherCellId == ushort.MaxValue)
                {
                    foreach (ref readonly var sphere in spheres)
                    {
                        var rad = sphere.Radius + PhysicsGlobals.Epsilon;
                        var center = Pos.Frame.GlobalToLocal(sphere.Center);

                        var dist = Vector3.Dot(center, portalPoly.Plane.Normal) + portalPoly.Plane.D;

                        if (dist > -rad && dist < rad)
                        {
                            checkOutside = true;
                            break;
                        }
                    }
                }
                else
                {
                    var otherCell = GetVisible(portal.OtherCellId);

                    if (otherCell != null)
                    {
                        foreach (ref readonly var sphere in spheres)
                        {
                            var center = otherCell.Pos.Frame.GlobalToLocal(sphere.Center);
                            var boundingType = otherCell.CellStructure.SphereIntersectsCell(center, sphere.Radius);

                            if (boundingType != BoundingType.Outside)
                            {
                                cellArray.AddCell(otherCell.Id, otherCell);
                                break;
                            }
                        }
                    }
                    else
                    {
                        foreach (ref readonly var sphere in spheres)
                        {
                            var center = Pos.Frame.GlobalToLocal(sphere.Center);
                            var radius = sphere.Radius + PhysicsGlobals.Epsilon;
                            var portalSide = portal.PortalSide;

                            var dist = Vector3.Dot(center, portalPoly.Plane.Normal) + portalPoly.Plane.D;

                            if (dist > -radius && portalSide || dist < radius && !portalSide)
                            {
                                cellArray.AddCell(portal.OtherCellId, null);
                                break;
                            }
                        }
                    }
                }
            }

            if (checkOutside)
                LandCell.AddAllOutsideCells(world, position, numSphere, spheres, cellArray);
        }

        private void InitStaticObjects()
        {
            StaticObjects = new List<PhysicsObj>(StaticObjectStabs.Count);

            foreach (var stab in StaticObjectStabs)
            {
                var staticObj = PhysicsObj.MakeObject(world, stab.Id, 0, false);

                if (staticObj == null)
                    continue;

                staticObj.DatObject = true;
                staticObj.AddObjToCell(this, stab.Frame.ToWorldFrame());

                if (staticObj.CurCell == null)
                {
                    staticObj.DestroyObject();
                    continue;
                }

                StaticObjects.Add(staticObj);
                CurLandblock.AddIfAnimated(staticObj);

                if (staticObj.HasMissingCells)
                    CurLandblock.AddIncompleteStatic(staticObj);
            }
        }

        public override bool PointInCell(Vector3 point)
        {
            var localPoint = Pos.Frame.GlobalToLocal(point);

            return CellStructure.PointInCell(localPoint);
        }

        public bool IsVisibleIndoors(ObjCell cell)
        {
            var blockDist = LandDefs.GetBlockDist(Id, cell.Id);

            if (blockDist == 0 && IsOnVisibleList(cell.Id & 0xFFFF))
                return true;

            return SeenOutside && blockDist <= 1;
        }

        public override bool HandleMoveRestriction(Transition transition)
        {
            return true;
        }
    }
}
