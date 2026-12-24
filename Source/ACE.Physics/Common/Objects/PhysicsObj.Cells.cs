using System;
using System.Collections.Generic;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    public partial class PhysicsObj
    {
        // the cells the object reaches into; kept between calls, and never emptied
        private CellArray cellArray;

        // The set for an object that does not move, which nobody looks at again: one for each thread, not one kept by every such object
        [ThreadStatic]
        private static CellArray staticCellArray;

        // the object's entry in each cell it reaches into
        private readonly List<ShadowObj> shadowObjects = new List<ShadowObj>(1);

        // entries taken out of their cells, for the next cells: a moving object leaves its cells and enters them again at every step
        private List<ShadowObj> spareShadows;

        public bool EnteringWorld { get; private set; }

        /// <summary>
        /// The object's entry in each cell it reaches into, its own cell included.
        /// </summary>
        public IReadOnlyList<ShadowObj> ShadowObjects => shadowObjects;

        /// <summary>
        /// Whether an object that does not move reached for a cell that was not there when its cells were worked out,
        /// or has forgotten one since. A landblock that arrives next to it has its cells worked out again.
        /// </summary>
        public bool HasMissingCells { get; private set; }

        /// <summary>
        /// Puts an object that does not move into a cell, at a place in it, and into the cells it reaches from there.
        /// </summary>
        public void AddObjToCell(ObjCell newCell, in WorldFrame newFrame)
        {
            EnterCell(newCell);

            Position.Frame = newFrame;

            if (PartArray != null && (State & PhysicsState.ParticleEmitter) == 0)
                PartArray.SetFrame(Position.Frame);

            UpdateChildrenInternal();

            CalcCrossCellsStatic();
        }

        /// <returns>Whether every cell of the set was there.</returns>
        private bool AddShadowsToCell(CellArray cells)
        {
            var complete = true;

            foreach (var cell in cells.Cells.Values)
            {
                if (cell == null)
                {
                    complete = false;
                    continue;
                }

                var shadowObj = TakeShadow(cell);

                var existing = FindShadow(cell.Id);

                if (existing < 0)
                    shadowObjects.Add(shadowObj);
                else
                    shadowObjects[existing] = shadowObj;

                cell.AddShadowObject(shadowObj);
            }

            if (Children != null)
            {
                foreach (var child in Children.Objects)
                    child.AddShadowsToCell(cells);
            }

            return complete;
        }

        private ShadowObj TakeShadow(ObjCell cell)
        {
            if (spareShadows == null || spareShadows.Count == 0)
                return new ShadowObj(this, cell);

            var last = spareShadows.Count - 1;
            var shadowObj = spareShadows[last];

            spareShadows.RemoveAt(last);
            shadowObj.Cell = cell;

            return shadowObj;
        }

        private int FindShadow(uint cellId)
        {
            for (var i = 0; i < shadowObjects.Count; i++)
            {
                if (shadowObjects[i].Cell.Id == cellId)
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Drops the object's entry for a cell without telling the cell. For a cell that is going away.
        /// </summary>
        public void ForgetShadow(uint cellId)
        {
            var existing = FindShadow(cellId);

            if (existing >= 0)
            {
                shadowObjects.RemoveAt(existing);
                HasMissingCells = true;
            }
        }

        public void RemoveShadowsFromCells()
        {
            foreach (var shadowObj in shadowObjects)
            {
                if (shadowObj.Cell != null)
                    shadowObj.Cell.RemoveShadowObject(shadowObj);
            }

            if (shadowObjects.Count > 0)
                (spareShadows ??= new List<ShadowObj>(shadowObjects.Count)).AddRange(shadowObjects);

            shadowObjects.Clear();

            if (Children != null)
            {
                foreach (var child in Children.Objects)
                    child.RemoveShadowsFromCells();
            }
        }

        /// <summary>
        /// Works out which cells a moving object reaches into and enters it there.
        /// </summary>
        public void CalcCrossCells()
        {
            cellArray ??= new CellArray();
            cellArray.SetDynamic();

            if ((State & PhysicsState.HasPhysicsBSP) != 0)
                FindBboxCellList(cellArray);
            else if (PartArray != null && PartArray.GetNumCylsphere() != 0)
                ObjCell.FindCellList(World, Position, PartArray.GetCylSphere(), cellArray);
            else
            {
                var sphere = PartArray?.GetSortingSphere() ?? Sphere.Dummy;

                ObjCell.FindCellList(World, Position, sphere, cellArray);
            }

            RemoveShadowsFromCells();
            AddShadowsToCell(cellArray);
        }

        /// <summary>
        /// Works out which cells an object that does not move reaches into and enters it there.
        /// </summary>
        public void CalcCrossCellsStatic()
        {
            // looking for cells can load one, whose own objects then come through here
            var cells = staticCellArray ?? new CellArray();
            staticCellArray = null;

            if (PartArray != null && PartArray.GetNumCylsphere() != 0 && (State & PhysicsState.HasPhysicsBSP) == 0)
                ObjCell.FindCellList(World, Position, PartArray.GetCylSphere(), cells);
            else
                FindBboxCellList(cells);

            RemoveShadowsFromCells();
            HasMissingCells = !AddShadowsToCell(cells);

            // It starts empty, as retail's does: a cell that was missing the last time must not stay in the set as missing.
            // And it must not hold on to the cells of a landblock that is dropped.
            cells.Reset();
            staticCellArray = cells;
        }

        public void RecalcCrossCells()
        {
            // retail: without a cell id it stops here, unless it is a particle emitter being examined, which the library does not have
            if (PartArray == null || Position.Cell == 0)
                return;

            CalcCrossCells();

            if (Children != null)
            {
                foreach (var child in Children.Objects)
                    child.RecalcCrossCells();
            }
        }

        // the cells that the bounding boxes of the parts reach into
        private void FindBboxCellList(CellArray cells)
        {
            if (PartArray == null || CurCell == null)
                return;

            cells.AddedOutside = false;
            cells.AddCell(CurCell.Id, CurCell);

            for (var i = 0; i < cells.Cells.Count; i++)
            {
                var cell = cells.GetCellAt(i);

                if (cell == null)
                    continue;

                cell.FindTransitCells(PartArray, cells);
            }
        }

        public void ChangeCell(ObjCell newCell)
        {
            if (CurCell != null)
                LeaveCell(true);

            if (newCell == null)
            {
                SetCellId(0);
                CurCell = null;
                return;
            }

            EnterCell(newCell);

            RequestPos.Cell = newCell.Id;

            if (EnteringWorld)
                WeenieObj.OnEnterWorldCell();

            if (World.IsServer)
                TrackCellChange();

            WeenieObj.OnCellChanged();
        }

        private void EnterCell(ObjCell newCell)
        {
            if (PartArray == null)
                return;

            newCell.AddObject(this);

            if (Children != null)
            {
                foreach (var child in Children.Objects)
                    child.EnterCell(newCell);
            }

            CurCell = newCell;

            // the frame is not of the new cell yet: the caller sets it
            SetCellId(newCell.Id);

            if (!DatObject)
            {
                CurLandblock = World.GetLandblock(newCell.Id);

                if (CurLandblock != null)
                    CurLandblock.AddServerObject(this);
            }
        }

        private void LeaveCell(bool isChangingCell)
        {
            if (CurCell == null)
                return;

            CurCell.RemoveObject(this);

            if (Children != null)
            {
                foreach (var child in Children.Objects)
                    child.LeaveCell(isChangingCell);
            }

            CurCell = null;

            if (CurLandblock != null && !DatObject)
            {
                CurLandblock.RemoveServerObject(this);
                CurLandblock = null;
            }
        }

        public void SetCellId(uint newCellId)
        {
            Position.Cell = newCellId;

            if ((State & PhysicsState.ParticleEmitter) == 0 && PartArray != null)
                PartArray.SetCellId(newCellId);
        }

        /// <summary>
        /// Takes a position as the object's own without entering a cell.
        /// </summary>
        private void StorePosition(ref WorldPosition pos)
        {
            if ((pos.Cell & 0xFFFF) < 0x100)
                LandDefs.AdjustToOutside(ref pos);

            SetCellId(pos.Cell);
            SetFrame(pos.Frame);
        }

        /// <summary>
        /// Puts an object that is not in the world into it at a place.
        /// </summary>
        /// <returns>False when the object is attached to another, or when there is no room for it.</returns>
        public bool EnterWorld(WorldPosition pos)
        {
            EnteringWorld = true;

            StorePosition(ref pos);

            var slide = ProjectileTarget == null || WeenieObj.SlidesOnEntry;

            var result = EnterWorld(slide);

            EnteringWorld = false;

            return result;
        }

        /// <summary>
        /// Puts the object into the world where it is.
        /// </summary>
        public bool EnterWorld(bool slide)
        {
            if (Parent != null)
                return false;

            UpdateTime = World.CurrentTime;

            var flags = SetPositionFlags.Placement;

            if (slide)
                flags |= SetPositionFlags.Slide;

            if (SetPositionInPlace(flags) != SetPositionError.OK)
                return false;

            if ((State & PhysicsState.Static) == 0)
                TransientState |= TransientStateFlags.Active;

            if (PartArray != null)
                PartArray.HandleEnterWorld();


            return true;
        }

        private void PrepareToEnterWorld()
        {
            UpdateTime = World.CurrentTime;

            TrackPrepareToEnterWorld();

            if ((State & PhysicsState.Static) == 0)
            {
                if ((TransientState & TransientStateFlags.Active) == 0)
                    UpdateTime = World.CurrentTime;

                TransientState |= TransientStateFlags.Active;
            }
        }

        private void PrepareToLeaveVisibility()
        {
            RemoveShadowsFromCells();
            LeaveCell(false);

            TrackPrepareToLeaveVisibility();
        }

        public void LeaveVisibility()
        {
            PrepareToLeaveVisibility();
            StorePosition(ref Position);

            TransientState &= ~TransientStateFlags.Active;
        }

        public bool ReenterVisibility()
        {
            PrepareToEnterWorld();

            return SetPositionInPlace(SetPositionFlags.Placement | SetPositionFlags.Slide) == SetPositionError.OK;
        }

        /// <summary>
        /// Takes the object out of its cells. It keeps its place, with the cell cleared.
        /// </summary>
        public void LeaveWorld()
        {
            ReportCollisionEnd(true);

            if (objMaint != null)
                objMaint.RemoveObjectToBeDestroyed(this);

            TransientState &= ~TransientStateFlags.Active;

            RemoveShadowsFromCells();
            LeaveCell(false);

            SetCellId(0);

            ClearTransientStates();
        }

        private void ClearTransientStates()
        {
            TransientState &= ~TransientStateFlags.Contact;
            CalcAcceleration();

            var walkable = (TransientState & TransientStateFlags.OnWalkable) != 0;

            TransientState &= ~(TransientStateFlags.OnWalkable | TransientStateFlags.WaterContact);

            if (walkable)
                ManagersLeaveGround();

            CalcAcceleration();

            TransientState = 0;
        }

        private void ExitWorld()
        {
            if (PartArray != null)
                PartArray.HandleExitWorld();

            ManagersExitWorld();

            ReportCollisionEnd(true);
        }

        /// <summary>
        /// Takes the object out of the world for good.
        /// </summary>
        public void DestroyObject()
        {
            LeaveCell(false);
            RemoveShadowsFromCells();
            LeaveWorld();
            ExitWorld();

            if (objMaint != null)
                objMaint.DestroyObject();

            World.RemoveObject(this);
        }
    }
}
