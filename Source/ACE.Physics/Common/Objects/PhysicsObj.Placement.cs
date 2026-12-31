using System;
using System.Numerics;

using Microsoft.Extensions.Logging;

using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    public partial class PhysicsObj
    {
        /// <summary>
        /// How far above or below the ground a scattered place outdoors may be before it is left at the height it was asked for.
        /// </summary>
        public const float ScatterThresholdZ = 10.0f;

        /// <summary>
        /// When set, the object is put at places scattered around this one, whatever place a request names. A host sets it for the time of one request.
        /// </summary>
        public SetPosition ScatterPos;

        /// <summary>
        /// How many times the object was updated without a move. A host can stop updating an object that has had its first updates and is at rest.
        /// </summary>
        public int InitialUpdates;

        private Vector3 requestCachedVelocity;

        /// <summary>
        /// Puts the object at a place, in the way the flags of the request say.
        /// What the search does to the place (the cell that fits it, the place that was found), it does to the request.
        /// </summary>
        public SetPositionError SetPosition(SetPosition setPos)
        {
            var transition = MakePlacementTransition();

            var result = SetPositionInternal(ref setPos.Pos, setPos.Flags, setPos, transition);

            Transition.Release(transition);

            return result;
        }

        public SetPositionError SetPositionSimple(in WorldPosition pos, bool sliding)
        {
            var setPos = new SetPosition(pos, SetPositionFlags.Teleport | SetPositionFlags.SendPositionEvent);

            if (sliding)
                setPos.Flags |= SetPositionFlags.Slide;

            return SetPosition(setPos);
        }

        /// <summary>
        /// Puts the object again where it is. The search works on the object's own position, so a search that fails can still have changed its cell.
        /// </summary>
        public SetPositionError SetPositionInPlace(SetPositionFlags flags)
        {
            var transition = MakePlacementTransition();

            var result = SetPositionInternal(ref Position, flags, null, transition);

            Transition.Release(transition);

            return result;
        }

        /// <summary>
        /// Puts the object where the host asked it to be with <see cref="SetRequestPos"/>, as <see cref="SetPositionInPlace"/> does for its own position.
        /// </summary>
        public SetPositionError SetPositionToRequest(SetPositionFlags flags)
        {
            var transition = MakePlacementTransition();

            var result = SetPositionInternal(ref RequestPos, flags, null, transition);

            Transition.Release(transition);

            return result;
        }

        private Transition MakePlacementTransition()
        {
            var transition = Transition.MakeTransition();

            transition.InitObject(this, ObjectInfoState.Default);

            if (PartArray != null && PartArray.GetNumSphere() != 0)
                transition.InitSphere(PartArray.GetNumSphere(), PartArray.GetSphere(), Scale);
            else
                transition.InitSphere(1, Sphere.Dummy, 1.0f);

            return transition;
        }

        private SetPositionError SetPositionInternal(ref WorldPosition pos, SetPositionFlags flags, SetPosition request, Transition transition)
        {
            if (ScatterPos != null)
            {
                ScatterPos.Flags |= flags;
                return SetScatterPositionInternal(ScatterPos, transition);
            }

            var result = SetPositionInternal(ref pos, flags, transition);

            if (result != SetPositionError.OK && (flags & SetPositionFlags.Scatter) != 0 && request != null)
                return SetScatterPositionInternal(request, transition);

            return result;
        }

        private SetPositionError SetPositionInternal(ref WorldPosition pos, SetPositionFlags flags, Transition transition)
        {
            if (CurCell == null)
                PrepareToEnterWorld();

            var newCell = AdjustPosition(ref pos, transition.SpherePath.LocalSphere[0].Center, (flags & SetPositionFlags.DontCreateCells) != 0, true);

            if (newCell == null)
            {
                PrepareToLeaveVisibility();
                StorePosition(ref pos);
                SetActive(false);

                return SetPositionError.OK;
            }

            if (WeenieObj.IsStorage || WeenieObj.IsCorpse)
                return ForceIntoCell(newCell, pos);

            if (!CheckPositionInternal(newCell, ref pos, transition, flags))
                return HandleAllCollisions(transition.CollisionInfo, false, false) ? SetPositionError.Collided : SetPositionError.NoValidPosition;

            if (transition.SpherePath.CurCell == null)
                return SetPositionError.NoCell;

            var reportEntryCollisions = transition.CollisionInfo.CollideObject.Count > 0 && WeenieObj.CollidesOnEntry();

            if (EnteringWorld && World.IsServer && transition.SpherePath.CurPos.Landblock != pos.Landblock)
            {
                // the cell that fits the place and the cell the search ended in can be in different landblocks, for a place on or near an edge.
                // A server's object does not change its landblock on the way in: its host keeps it by the landblock that was asked for.
                // A client's takes the cell that was found, as in retail
                log.LogDebug("{Name} ({Id:X8}) entering the world at {Pos} resulted in {CurPos}, discarding", Name, Id, pos.ShortLoc(), transition.SpherePath.CurPos.ShortLoc());

                return SetPositionError.NoValidPosition;
            }

            if (!SetPositionInternal(transition))
                return SetPositionError.GeneralFailure;

            if (reportEntryCollisions)
                HandleAllCollisions(transition.CollisionInfo, false, false);

            return SetPositionError.OK;
        }

        /// <summary>
        /// Takes over where a transition ended: the place, the cell, what the object stands on and what it ran into.
        /// </summary>
        public bool SetPositionInternal(Transition transition)
        {
            var prevOnWalkable = (TransientState & TransientStateFlags.OnWalkable) != 0;
            var prevContact = (TransientState & TransientStateFlags.Contact) != 0;

            var transitCell = transition.SpherePath.CurCell;
            var curPos = transition.SpherePath.CurPos;

            if (transitCell == null)
            {
                PrepareToLeaveVisibility();
                StorePosition(ref curPos);
                SetActive(false);

                return true;
            }

            // the frame first, so that the position is whole when the object enters the new cell
            SetFrame(curPos.Frame);

            if (CurCell != null && transitCell.Id == CurCell.Id)
            {
                Position.Cell = curPos.Cell;

                if (PartArray != null && (State & PhysicsState.ParticleEmitter) == 0)
                    PartArray.SetCellId(curPos.Cell);

                if (Children != null)
                {
                    foreach (var child in Children.Objects)
                    {
                        child.Position.Cell = curPos.Cell;

                        if (child.PartArray != null && (child.State & PhysicsState.ParticleEmitter) == 0)
                            child.PartArray.SetCellId(curPos.Cell);
                    }
                }
            }
            else
            {
                ChangeCell(transitCell);
            }

            var collisions = transition.CollisionInfo;

            ContactPlaneCellId = collisions.ContactPlaneCellId;
            ContactPlane = collisions.ContactPlane;

            if (collisions.ContactPlaneValid)
                TransientState |= TransientStateFlags.Contact;
            else
                TransientState &= ~TransientStateFlags.Contact;

            CalcAcceleration();

            if (collisions.ContactPlaneIsWater)
                TransientState |= TransientStateFlags.WaterContact;
            else
                TransientState &= ~TransientStateFlags.WaterContact;

            if ((TransientState & TransientStateFlags.Contact) != 0)
            {
                SetOnWalkable(ContactPlane.Normal.Z >= PhysicsGlobals.FloorZ);
            }
            else
            {
                TransientState &= ~TransientStateFlags.OnWalkable;

                if (prevOnWalkable)
                    ManagersLeaveGround();

                CalcAcceleration();
            }

            SlidingNormal = collisions.SlidingNormal;

            if (collisions.SlidingNormalValid)
                TransientState |= TransientStateFlags.Sliding;
            else
                TransientState &= ~TransientStateFlags.Sliding;

            HandleAllCollisions(collisions, prevContact, prevOnWalkable);

            if (CurCell != null)
            {
                if ((State & PhysicsState.HasPhysicsBSP) != 0)
                {
                    CalcCrossCells();
                }
                else if (transition.CellArray.Cells.Count > 0)
                {
                    RemoveShadowsFromCells();
                    AddShadowsToCell(transition.CellArray);
                }
            }

            return true;
        }

        /// <summary>
        /// The cell that a position is in. The cell of the position is corrected to it.
        /// </summary>
        /// <param name="lowPt">A point of the object, against the position, that has to be inside an indoor cell.</param>
        /// <returns>Null when the position names no cell that exists, or a place indoors that is in no cell.</returns>
        private ObjCell AdjustPosition(ref WorldPosition position, Vector3 lowPt, bool dontCreateCells, bool searchCells)
        {
            var cellId = position.Cell & 0xFFFF;

            if ((cellId < 1 || cellId > 0x40) && (cellId < 0x100 || cellId > 0xFFFD) && cellId != 0xFFFF)
                return null;

            if (cellId < 0x100)
            {
                LandDefs.AdjustToOutside(ref position);

                return position.Cell == 0 ? null : World.GetLandCell(position.Cell);
            }

            var visibleCell = World.GetLandCell(position.Cell) as EnvCell;

            if (visibleCell == null)
                return null;

            var point = position.LocalToGlobal(lowPt);

            var child = visibleCell.FindVisibleChildCell(point, searchCells);

            if (child != null)
            {
                position.Cell = child.Id;
                return child;
            }

            if (!visibleCell.SeenOutside)
                return null;

            LandDefs.AdjustToOutside(ref position);

            return position.Cell == 0 ? null : World.GetLandCell(position.Cell);
        }

        /// <summary>
        /// Whether the object has room at a place.
        /// A search that may not move the object aside accepts a place it was moved from only a little, and hands that place back.
        /// </summary>
        private bool CheckPositionInternal(ObjCell newCell, ref WorldPosition newPos, Transition transition, SetPositionFlags flags)
        {
            transition.InitPath(newCell, newPos);

            if ((flags & SetPositionFlags.Slide) == 0)
                transition.SpherePath.PlacementAllowsSliding = false;

            if (!transition.FindValidPosition())
                return false;

            if ((flags & SetPositionFlags.Slide) != 0)
                return true;

            var diff = transition.SpherePath.CurPos.Frame.Origin - newPos.Frame.Origin;

            // the differences are compared as they are, not their sizes: a move in the negative direction passes, however far
            if (transition.SpherePath.CurPos.Cell == newCell.Id && diff.X < 0.05f && diff.Y < 0.05f)
            {
                newPos.Frame.Origin = transition.SpherePath.CurPos.Frame.Origin;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Puts the object into a cell at a place, with no search for room.
        /// </summary>
        public SetPositionError ForceIntoCell(ObjCell newCell, in WorldPosition pos)
        {
            if (newCell == null)
                return SetPositionError.NoCell;

            SetFrame(pos.Frame);

            if (CurCell == null || CurCell.Id != newCell.Id)
            {
                ChangeCell(newCell);
                CalcCrossCells();
            }

            return SetPositionError.OK;
        }

        private SetPositionError SetScatterPositionInternal(SetPosition setPos, Transition transition)
        {
            var result = SetPositionError.GeneralFailure;

            for (var i = 0; i < setPos.NumTries; i++)
            {
                var newPos = setPos.Pos;

                newPos.Frame.Origin.X += (float)ThreadSafeRandom.Next(-1.0f, 1.0f) * setPos.RadX;
                newPos.Frame.Origin.Y += (float)ThreadSafeRandom.Next(-1.0f, 1.0f) * setPos.RadY;

                if ((newPos.Cell & 0xFFFF) < 0x100)
                {
                    newPos.Frame.Origin.X = Math.Clamp(newPos.Frame.Origin.X, 0.5f, 191.5f);
                    newPos.Frame.Origin.Y = Math.Clamp(newPos.Frame.Origin.Y, 0.5f, 191.5f);
                }

                var indoors = (newPos.Cell & 0xFFFF) >= 0x100;

                if (!indoors)
                {
                    LandDefs.AdjustToOutside(ref newPos);

                    var landCell = (LandCell)World.GetLandCell(newPos.Cell);

                    // only on a slope that can be walked on
                    var walkable = landCell.FindTerrainPoly(newPos.Frame.Origin);

                    if (walkable == null || !IsValidWalkable(walkable.Plane.Normal))
                        continue;

                    // a cell with a building keeps the height that was asked for
                    if (!landCell.HasBuilding)
                    {
                        var landblock = World.GetLandblock(newPos.Cell);

                        var groundZ = landblock.GetZ(newPos.Frame.Origin) + 0.05f;

                        if (Math.Abs(newPos.Frame.Origin.Z - groundZ) > ScatterThresholdZ)
                            log.LogDebug("{Name} ({Id:X8}) scattered outdoors to {NewPos}, ground at {GroundZ}: too far from the ground, height left as it is", Name, Id, newPos, groundZ);
                        else
                            newPos.Frame.Origin.Z = groundZ;
                    }
                }
                else
                {
                    var landblock = World.GetLandblock(newPos.Cell);

                    var found = false;

                    foreach (var envCell in landblock.GetEnvCells())
                    {
                        if (envCell.PointInCell(newPos.Frame.Origin))
                        {
                            newPos.Cell = envCell.Id;
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                        continue;
                }

                result = SetPositionInternal(ref newPos, setPos.Flags, transition);

                if (result == SetPositionError.OK)
                    break;
            }

            return result;
        }

        /// <summary>
        /// Moves the object to a place in its cell. A frame that is valid but for its heading loses its heading.
        /// </summary>
        public void SetFrame(WorldFrame frame)
        {
            if (!frame.IsValid() && frame.IsValidExceptForHeading())
                frame.Orientation = new Quaternion(0, 0, 0, 0);

            Position.Frame = frame;

            // a world that does not ask for all parts moves only the parts that can be run into
            if (PartArray != null && (State & PhysicsState.ParticleEmitter) == 0 && ((State & PhysicsState.HasPhysicsBSP) != 0 || World.UpdateAllParts))
                PartArray.SetFrame(frame);

            UpdateChildrenInternal();
        }

        /// <summary>
        /// Moves the object and all its parts to a place in its cell.
        /// </summary>
        public void SetInitialFrame(in WorldFrame frame)
        {
            Position.Frame = frame;

            if (PartArray != null && (State & PhysicsState.ParticleEmitter) == 0)
                PartArray.SetFrame(frame);

            UpdateChildrenInternal();
        }

        public void SetOnWalkable(bool isOnWalkable)
        {
            var prevOnWalkable = (TransientState & TransientStateFlags.OnWalkable) != 0;

            if (isOnWalkable)
                TransientState |= TransientStateFlags.OnWalkable;
            else
                TransientState &= ~TransientStateFlags.OnWalkable;

            if (prevOnWalkable)
            {
                if (!isOnWalkable)
                    ManagersLeaveGround();
            }
            else
            {
                if (isOnWalkable)
                    ManagersHitGround();
            }

            CalcAcceleration();
        }

        public void CalcAcceleration()
        {
            if ((TransientState & TransientStateFlags.Contact) != 0 && (TransientState & TransientStateFlags.OnWalkable) != 0 && (State & PhysicsState.Sledding) == 0)
                Omega = Acceleration = Vector3.Zero;
            else if ((State & PhysicsState.Gravity) != 0)
                Acceleration = new Vector3(0, 0, PhysicsGlobals.Gravity);
            else
                Acceleration = Vector3.Zero;
        }

        private void CalcFriction(double quantum, float velocityMag2)
        {
            if ((TransientState & TransientStateFlags.OnWalkable) == 0)
                return;

            var angle = Vector3.Dot(Velocity, ContactPlane.Normal);

            if (angle >= 0.25f)
                return;

            Velocity -= ContactPlane.Normal * angle;

            var friction = Friction;

            if ((State & PhysicsState.Sledding) != 0)
            {
                if (velocityMag2 < 1.5625f)
                    friction = 1.0f;
                else if (velocityMag2 >= 6.25f && ContactPlane.Normal.Z < Math.Cos(0.1745329251994329))
                    friction = 0.2f;
            }

            var scalar = (float)Math.Pow(1.0f - friction, quantum);

            Velocity *= scalar;
        }

        /// <summary>
        /// Whether the object, with its extent, lies within its landblock.
        /// </summary>
        public bool ObjWithinBlock()
        {
            var sortingSphere = (PartArray != null ? PartArray.GetSortingSphere() : null) ?? Sphere.Dummy;

            var globCenter = Position.Frame.LocalToGlobal(sortingSphere.Center);

            if ((State & PhysicsState.HasPhysicsBSP) != 0)
            {
                if (globCenter.X >= sortingSphere.Radius && globCenter.Y >= sortingSphere.Radius)
                {
                    var blockRadius = LandDefs.BlockLength - sortingSphere.Radius;

                    if (globCenter.X < blockRadius)
                        return globCenter.Y < blockRadius;
                }

                return false;
            }

            if (PartArray != null && PartArray.GetNumCylsphere() > 0)
            {
                foreach (var cylSphere in PartArray.GetCylSphere())
                {
                    globCenter = Position.Frame.LocalToGlobal(cylSphere.LowPoint);

                    if (globCenter.X < cylSphere.Radius || globCenter.Y < cylSphere.Radius)
                        return false;

                    var blockRadius = LandDefs.BlockLength - cylSphere.Radius;

                    if (globCenter.X >= blockRadius || globCenter.Y >= blockRadius)
                        return false;
                }

                return true;
            }

            if (PartArray != null && PartArray.GetNumSphere() > 0)
                return LandDefs.InBlock(globCenter, sortingSphere.Radius);

            return LandDefs.InBlock(Position.Frame.Origin, 0.0f);
        }

        /// <summary>
        /// Whether the object is in a cell and every cell it reaches into exists.
        /// </summary>
        public bool IsCompletelyVisible()
        {
            if (CurCell == null || shadowObjects.Count == 0)
                return false;

            foreach (var shadowObj in shadowObjects)
            {
                if (shadowObj.Cell == null)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Notes where the host wants the object to be. <see cref="UpdateObjectServer"/> moves it there.
        /// </summary>
        /// <param name="cell">The cell of the place, or null to work it out from the place.</param>
        /// <param name="blockCellId">A cell of the landblock, for an object that is in no cell yet.</param>
        public void SetRequestPos(Vector3 pos, Quaternion rotation, ObjCell cell, uint blockCellId)
        {
            RequestPos.Frame.Origin = pos;
            RequestPos.Frame.Orientation = rotation;

            if (CurCell == null)
            {
                CurCell = World.GetLandCell(blockCellId);

                if (CurCell == null)
                    return;
            }

            if (cell != null)
                RequestPos.Cell = cell.Id;
            else if ((CurCell.Id & 0xFFFF) < 0x100)
                RequestPos.Cell = LandDefs.GetOutdoorCell(CurCell.Id, RequestPos.Frame.Origin);
            else
            {
                // the indoor cell of the landblock that the place is in; none leaves the cell as it was
                var landblock = World.GetLandblock(CurCell.Id);

                if (landblock != null)
                {
                    foreach (var envCell in landblock.GetEnvCells())
                    {
                        if (envCell.PointInCell(RequestPos.Frame.Origin))
                        {
                            RequestPos.Cell = envCell.Id;
                            break;
                        }
                    }
                }
            }

            requestCachedVelocity = CachedVelocity;
        }

        /// <summary>
        /// Puts the object at a place without a search: the host's word on where it is.
        /// </summary>
        private void SetCurrentPos(in WorldPosition newPos)
        {
            Position.Cell = newPos.Cell;
            Position.Frame = newPos.Frame;

            if (CurCell == null || CurCell.Id != Position.Cell)
            {
                var newCell = World.GetLandCell(newPos.Cell);

                if (WeenieObj.LastContact && newCell is LandCell landCell)
                {
                    var walkable = landCell.FindTerrainPoly(newPos.Frame.Origin);

                    if (walkable != null)
                    {
                        ContactPlaneCellId = newPos.Cell;
                        ContactPlane = walkable.Plane;
                    }
                }

                ChangeCell(newCell);
            }

            // the object now stands here: enter it in the cells of this position,
            // or it stays listed only in the cells it came from and nothing here can collide with it
            if (CurCell != null)
                CalcCrossCells();

            CachedVelocity = requestCachedVelocity;
        }

        /// <summary>
        /// Attaches an object to a place this object's setup names, such as a hand.
        /// </summary>
        public bool AddChild(PhysicsObj obj, int where)
        {
            if (PartArray == null || obj.Id == Id)
                return false;

            var location = PartArray.Setup.GetHoldingLocation(where);

            if (location == null)
                return false;

            Children ??= new ChildList();
            Children.AddChild(obj, location.Frame.ToWorldFrame(), location.PartId, where);

            return true;
        }

        /// <summary>
        /// Attaches an object to a part of this one, or to the object itself for part -1.
        /// </summary>
        public bool AddChild(PhysicsObj obj, int partIdx, in WorldFrame frame)
        {
            if (obj.Id == Id)
                return false;

            if (PartArray == null || partIdx != -1 && partIdx >= PartArray.NumParts)
                return false;

            Children ??= new ChildList();
            Children.AddChild(obj, frame, partIdx, 0);

            return true;
        }

        private void UpdateChild(PhysicsObj childObj, int partIdx, in WorldFrame childFrame)
        {
            // retail: the part number is unsigned, so -1 (the object itself) is past the last part. (ACE.Server's physics compares it
            // signed and would index with -1. Nothing on a server attaches an object to another.)
            var frame = (uint)partIdx >= (uint)PartArray.NumParts ?
                WorldFrame.Combine(Position.Frame, childFrame) : WorldFrame.Combine(PartArray.Parts[partIdx].Pos.Frame, childFrame);

            childObj.SetFrame(frame);

            if (childObj.scriptManager != null)
                childObj.scriptManager.UpdateScripts();
        }

        private void UpdateChildrenInternal()
        {
            if (PartArray == null || Children == null || Children.NumObjects == 0)
                return;

            for (var i = 0; i < Children.Objects.Count; i++)
                UpdateChild(Children.Objects[i], Children.PartNumbers[i], Children.Frames[i]);
        }

        public bool SetParent(PhysicsObj obj, int where)
        {
            if (obj == null || !obj.AddChild(this, where))
                return false;

            UnsetParent();
            LeaveWorld();

            Parent = obj;

            if (obj.CurCell != null)
            {
                ChangeCell(obj.CurCell);

                if (obj.Children != null)
                {
                    var index = obj.Children.FindChildIndex(this);

                    if (index != -1)
                    {
                        obj.UpdateChild(this, obj.Children.PartNumbers[index], obj.Children.Frames[index]);
                        RecalcCrossCells();
                    }
                }
            }

            if ((Parent.State & PhysicsState.Hidden) != 0)
                State |= PhysicsState.NoDraw;

            return true;
        }

        public bool SetParent(PhysicsObj obj, int partIdx, in WorldFrame frame)
        {
            if (obj == null || !obj.AddChild(this, partIdx, frame))
                return false;

            UnsetParent();
            LeaveWorld();

            Parent = obj;

            if (obj.CurCell != null)
            {
                ChangeCell(obj.CurCell);
                obj.UpdateChild(this, partIdx, frame);
                RecalcCrossCells();
            }

            return true;
        }

        public void UnsetParent()
        {
            if (Parent == null)
                return;

            if (Parent.Children != null)
                Parent.Children.RemoveChild(this);

            if ((Parent.State & PhysicsState.Hidden) != 0)
                State &= ~PhysicsState.Hidden;

            Parent = null;
            UpdateTime = World.CurrentTime;

            ClearTransientStates();
        }

        public void UnparentChildren()
        {
            if (Children == null)
                return;

            // a child takes itself off the list as it is detached
            for (var i = Children.Objects.Count - 1; i >= 0; i--)
                Children.Objects[i].UnsetParent();
        }
    }
}
