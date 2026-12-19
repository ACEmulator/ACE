using System;
using System.Collections.Generic;

using ACE.DatLoader.Entity;
using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A building: the shell that stands on a land cell, with portals into its indoor cells.
    /// </summary>
    public sealed class BuildingObj : PhysicsObj
    {
        public readonly List<CBldPortal> Portals;
        public readonly uint NumLeaves;

        private List<EnvCell> buildingCells;

        private BuildingObj(PhysicsWorld world, List<CBldPortal> portals, uint numLeaves)
            : base(world)
        {
            Portals = portals;
            NumLeaves = numLeaves;
        }

        /// <summary>
        /// The id of the landblock the building stands on.
        /// </summary>
        public uint LandblockId => CurCell.Id | 0xFFFF;

        /// <returns>Null when the model cannot be made.</returns>
        public static BuildingObj MakeBuilding(PhysicsWorld world, uint buildingId, List<CBldPortal> portals, uint numLeaves)
        {
            var building = new BuildingObj(world, portals, numLeaves);

            if (!building.InitObjectBegin(0, false) || !building.InitPartArrayObject(buildingId, true))
                return null;

            // a building carries the id of its model
            building.Id = buildingId;

            if (!building.InitObjectEnd())
                return null;

            return building;
        }

        public void AddToCell(LandCell newCell)
        {
            // a land cell keeps the first building it was given
            if (newCell.Building == null)
                newCell.Building = this;
            SetCellId(newCell.Id);
            CurCell = newCell;
        }

        public void Remove()
        {
            ((LandCell)CurCell).Building = null;
            SetCellId(0);
            CurCell = null;
        }

        public TransitionState FindBuildingCollisions(Transition transition)
        {
            if (PartArray == null)
                return TransitionState.OK;

            transition.SpherePath.BuildingCheck = true;

            var transitionState = PartArray.Parts[0].FindObjCollisions(transition);

            transition.SpherePath.BuildingCheck = false;

            if (transitionState != TransitionState.OK && (transition.ObjectInfo.State & ObjectInfoState.Contact) == 0)
                transition.CollisionInfo.CollidedWithEnvironment = true;

            return transitionState;
        }

        public void FindBuildingTransitCells(in WorldPosition position, int numSphere, ReadOnlySpan<Sphere> spheres, CellArray cellArray, SpherePath path)
        {
            foreach (var portal in Portals)
            {
                var otherCell = GetOtherCell(portal, CurCell.Id);

                if (otherCell != null)
                    otherCell.CheckBuildingTransit(portal.OtherPortalId, spheres, cellArray, path);
            }
        }

        public void FindBuildingTransitCells(PartArray parts, CellArray cellArray)
        {
            foreach (var portal in Portals)
            {
                var otherCell = GetOtherCell(portal, CurCell.Id);

                if (otherCell != null)
                    otherCell.CheckBuildingTransit(portal.OtherPortalId, parts, cellArray);
            }
        }

        /// <summary>
        /// The indoor cells of the building: the ones behind its portals and every cell that can be seen from those.
        /// </summary>
        public List<EnvCell> GetBuildingCells()
        {
            if (buildingCells != null)
                return buildingCells;

            buildingCells = new List<EnvCell>();

            foreach (var portal in Portals)
                AddCellsRecursive(GetOtherCell(portal, LandblockId));

            return buildingCells;
        }

        private void AddCellsRecursive(EnvCell cell)
        {
            if (cell == null || buildingCells.Contains(cell))
                return;

            buildingCells.Add(cell);

            foreach (var visibleCell in cell.VisibleCells)
                AddCellsRecursive(visibleCell);
        }

        private EnvCell GetOtherCell(CBldPortal portal, uint landblockId)
        {
            return (EnvCell)World.GetLandCell(landblockId & 0xFFFF0000 | portal.OtherCellId);
        }
    }
}
