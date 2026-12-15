using System.Numerics;

using Microsoft.Extensions.Logging;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    public partial class PhysicsObj
    {
        /// <summary>
        /// The shortest time, in seconds, between two updates of an object.
        /// </summary>
        public const float TickRate = 1.0f / 30.0f;

        /// <summary>
        /// Moves the object on to the time of the world, in steps. In a server's world only when enough time has passed since it was
        /// last moved. In a client's world as the retail client does: whenever it is called, and objects far from the player rest.
        /// </summary>
        /// <returns>Whether the object was updated.</returns>
        public bool UpdateObject()
        {
            if (Parent != null || CurCell == null || (State & PhysicsState.Frozen) != 0)
            {
                TransientState &= ~TransientStateFlags.Active;
                return false;
            }

            if (!World.IsServer)
                return UpdateObjectAsClient();

            PhysicsTimerCurrentTime = UpdateTime;

            var deltaTime = World.CurrentTime - UpdateTime;

            if (deltaTime < TickRate)
                return false;

            // too long ago to catch up: the time is dropped
            if (deltaTime > PhysicsGlobals.HugeQuantum)
            {
                UpdateTime = World.CurrentTime;
                return false;
            }

            while (deltaTime > PhysicsGlobals.MaxQuantum)
            {
                PhysicsTimerCurrentTime += PhysicsGlobals.MaxQuantum;
                UpdateObjectInternal(PhysicsGlobals.MaxQuantum);
                deltaTime -= PhysicsGlobals.MaxQuantum;
            }

            if (deltaTime > PhysicsGlobals.MinQuantum)
            {
                PhysicsTimerCurrentTime += deltaTime;
                UpdateObjectInternal(deltaTime);
            }

            UpdateTime = PhysicsTimerCurrentTime;

            return true;
        }

        /// <summary>
        /// Makes the next update count from now, or from a time before now.
        /// </summary>
        public void StartTimer(double delta = 0)
        {
            UpdateTime = World.CurrentTime - delta;
        }

        private void UpdateObjectInternal(double quantum)
        {
            if ((TransientState & TransientStateFlags.Active) == 0 || CurCell == null)
                return;

            if ((TransientState & TransientStateFlags.CheckEthereal) != 0)
                SetEthereal(false, false);

            JumpedThisFrame = false;

            var newPos = new WorldPosition(Position.Cell, WorldFrame.Identity);

            UpdatePositionInternal(quantum, ref newPos.Frame);

            if (PartArray != null && PartArray.GetNumSphere() != 0)
            {
                if (newPos.Frame.IsSamePlace(Position.Frame))
                {
                    CachedVelocity = Vector3.Zero;
                    SetFrame(newPos.Frame);
                    InitialUpdates++;
                }
                else
                {
                    if ((State & PhysicsState.AlignPath) != 0)
                    {
                        var diff = newPos.Frame.Origin - Position.Frame.Origin;

                        newPos.Frame.SetVectorHeading(Vector3.Normalize(diff));
                    }
                    else if ((State & PhysicsState.Sledding) != 0 && Velocity != Vector3.Zero)
                        newPos.Frame.SetVectorHeading(Vector3.Normalize(Velocity));

                    if (LandDefs.GetBlockDist(Position.Cell, newPos.Cell) > 1)
                    {
                        log.LogWarning("WARNING: failed transition for {Name} from {Position} to {NewPos}", Name, Position, newPos);
                        return;
                    }

                    var transit = FindTransition(Position, newPos, false);

                    if (transit != null && transit.SpherePath.CurCell != null)
                    {
                        CachedVelocity = Position.GetOffset(transit.SpherePath.CurPos) / (float)quantum;

                        SetPositionInternal(transit);
                    }
                    else
                    {
                        if (IsPlayer)
                            log.LogDebug("{Name} ({Id:X8}).UpdateObjectInternal({Quantum}) - failed transition from {Position} to {NewPos}", Name, Id, quantum, Position, newPos);
                        else if (transit != null)
                            log.LogWarning("{Name} ({Id:X8}).UpdateObjectInternal({Quantum}) - avoided CurCell=null from {Position} to {NewPos}", Name, Id, quantum, Position, newPos);

                        // the object stays where it is, and turns as it would have
                        newPos.Frame.Origin = Position.Frame.Origin;

                        SetInitialFrame(newPos.Frame);
                        CachedVelocity = Vector3.Zero;
                    }

                    if (transit != null)
                        Transition.Release(transit);
                }
            }
            else
            {
                // an object without spheres does not move, it only turns
                if (!HasMovementManager && (TransientState & TransientStateFlags.OnWalkable) != 0)
                    TransientState &= ~TransientStateFlags.Active;

                newPos.Frame.Origin = Position.Frame.Origin;

                SetFrame(newPos.Frame);
                CachedVelocity = Vector3.Zero;
                InitialUpdates++;
            }

            ManagersUseTime();
        }

        /// <summary>
        /// Where the object would be after a time, if nothing were in the way: its animation, what holds or moves it, its speed and its spin.
        /// </summary>
        private void UpdatePositionInternal(double quantum, ref WorldFrame newFrame)
        {
            var offsetFrame = WorldFrame.Identity;

            if ((State & PhysicsState.Hidden) == 0)
            {
                if (PartArray != null)
                    PartArray.Update(quantum, ref offsetFrame);

                // an animation moves the object only while it stands on the ground
                if ((TransientState & TransientStateFlags.OnWalkable) != 0)
                    offsetFrame.Origin *= Scale;
                else
                    offsetFrame.Origin *= 0.0f;
            }

            ManagersAdjustOffset(ref offsetFrame, quantum);

            newFrame = WorldFrame.Combine(Position.Frame, offsetFrame);

            if ((State & PhysicsState.Hidden) == 0)
                UpdatePhysicsInternal((float)quantum, ref newFrame);

            ProcessHooks();
        }

        private void UpdatePhysicsInternal(float quantum, ref WorldFrame frameOffset)
        {
            var velocityMag2 = Velocity.LengthSquared();

            if (velocityMag2 <= 0.0f)
            {
                if (!HasMovementManager && (TransientState & TransientStateFlags.OnWalkable) != 0)
                    TransientState &= ~TransientStateFlags.Active;
            }
            else
            {
                if (velocityMag2 > PhysicsGlobals.MaxVelocitySquared)
                {
                    Velocity = Vector3.Normalize(Velocity) * PhysicsGlobals.MaxVelocity;
                    velocityMag2 = PhysicsGlobals.MaxVelocitySquared;
                }

                CalcFriction(quantum, velocityMag2);

                if (velocityMag2 - PhysicsGlobals.SmallVelocitySquared < PhysicsGlobals.Epsilon)
                    Velocity = Vector3.Zero;

                var movement = Acceleration * 0.5f * quantum * quantum + Velocity * quantum;

                frameOffset.Origin += movement;
            }

            Velocity += Acceleration * quantum;

            frameOffset.GRotate(Omega * quantum);
        }

        /// <summary>
        /// For an object whose place the host decides (a player): moves it to the requested place through whatever is in the way, then puts it there.
        /// </summary>
        /// <param name="forcePos">Whether the object is put at the requested place when the move ended elsewhere.</param>
        /// <returns>False when the requested place cannot be reached from where the object is.</returns>
        public bool UpdateObjectServer(bool forcePos = true)
        {
            var deltaTime = World.CurrentTime - UpdateTime;

            var teleporting = WeenieObj.IsTeleporting;

            var success = true;

            if (!teleporting)
                success = UpdateObjectInternalServer(deltaTime);

            if (forcePos && success)
                SetCurrentPos(RequestPos);

            if ((TransientState & TransientStateFlags.Contact) != 0)
                CachedVelocity = Vector3.Zero;

            if (teleporting)
            {
                SetPositionToRequest(SetPositionFlags.SendPositionEvent | SetPositionFlags.Slide | SetPositionFlags.Placement | SetPositionFlags.Teleport);

                // an object that arrives in the air starts to fall
                if ((TransientState & TransientStateFlags.OnWalkable) == 0)
                    Velocity = new Vector3(0, 0, -PhysicsGlobals.Epsilon);
            }

            UpdateTime = World.CurrentTime;

            return success;
        }

        private bool UpdateObjectInternalServer(double quantum)
        {
            if (LandDefs.GetBlockDist(Position.Cell, RequestPos.Cell) > 1)
            {
                log.LogWarning("WARNING: failed transition for {Name} from {Position} to {RequestPos}", Name, Position, RequestPos);
                return false;
            }

            // entering a cell on the way sets the cell of the request
            var requestCell = RequestPos.Cell;

            var transit = FindTransition(Position, RequestPos, false);

            if (transit != null)
            {
                CachedVelocity = Position.GetOffset(transit.SpherePath.CurPos) / (float)quantum;

                SetPositionInternal(transit);

                Transition.Release(transit);
            }
            else
                log.LogDebug("{Name}.UpdateObjectInternalServer({Quantum}) - failed transition from {Position} to {RequestPos}", Name, quantum, Position, RequestPos);

            ManagersUseTime();

            return RequestedLandblockReached(requestCell);
        }

        // only one landblock is checked: the one that new characters start in
        private bool RequestedLandblockReached(uint requestCell)
        {
            return requestCell >> 16 != 0x18A || CurCell != null && CurCell.Id >> 16 == requestCell >> 16;
        }

        /// <summary>
        /// As <see cref="UpdateObjectServer"/>, but the object is first moved by its own physics, in steps, and the requested place is then taken as it is.
        /// </summary>
        public bool UpdateObjectServerNew(bool forcePos = true)
        {
            if (Parent != null || CurCell == null || (State & PhysicsState.Frozen) != 0)
            {
                TransientState &= ~TransientStateFlags.Active;
                return false;
            }

            PhysicsTimerCurrentTime = UpdateTime;

            var deltaTime = World.CurrentTime - UpdateTime;

            var isTeleport = WeenieObj.IsTeleporting;

            if (deltaTime > PhysicsGlobals.HugeQuantum && !isTeleport)
            {
                UpdateTime = World.CurrentTime;
                return false;
            }

            var requestCell = RequestPos.Cell;

            var success = true;

            if (!isTeleport)
            {
                if (LandDefs.GetBlockDist(Position.Cell, RequestPos.Cell) > 1)
                {
                    log.LogWarning("WARNING: failed transition for {Name} from {Position} to {RequestPos}", Name, Position, RequestPos);
                    success = false;
                }

                while (deltaTime > PhysicsGlobals.MaxQuantum)
                {
                    PhysicsTimerCurrentTime += PhysicsGlobals.MaxQuantum;
                    UpdateObjectInternal(PhysicsGlobals.MaxQuantum);
                    deltaTime -= PhysicsGlobals.MaxQuantum;
                }

                if (deltaTime > PhysicsGlobals.MinQuantum)
                {
                    PhysicsTimerCurrentTime += deltaTime;
                    UpdateObjectInternal(deltaTime);
                }

                success &= RequestedLandblockReached(requestCell);
            }

            RequestPos.Cell = requestCell;

            if (forcePos && success)
            {
                // the way to the requested place is searched only for what the object runs into on it
                var transit = FindTransition(Position, RequestPos, false);

                if (transit != null)
                {
                    var prevContact = (TransientState & TransientStateFlags.Contact) != 0;

                    foreach (var collideObject in transit.CollisionInfo.CollideObject)
                        TrackObjectCollision(collideObject, prevContact);

                    Transition.Release(transit);
                }

                SetCurrentPos(RequestPos);
            }

            if (isTeleport)
                SetPositionToRequest(SetPositionFlags.SendPositionEvent | SetPositionFlags.Slide | SetPositionFlags.Placement | SetPositionFlags.Teleport);

            UpdateTime = PhysicsTimerCurrentTime;

            return success;
        }
    }
}
