using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    // What a client does with an object: it takes the server's word for where the object is, what it is doing and what state it is in.
    // Written from the retail client. ACE.Server's physics has these paths too, but nothing there calls them and some could not run.
    public partial class PhysicsObj
    {
        /// <summary>
        /// The way from the world's player object to this one, as of this object's last update in a client's world.
        /// </summary>
        public Vector3 PlayerVector = Vector3.UnitZ;

        /// <summary>
        /// The length of <see cref="PlayerVector"/>. An object that was never updated is as far away as can be.
        /// </summary>
        public float PlayerDistance = float.MaxValue;

        /// <summary>
        /// The server says where the object is. Near the player it is walked there, far away it is put there, and it is teleported when the
        /// server says it has teleported or when it is in no cell.
        /// </summary>
        /// <param name="teleportTimestamp">The server's count of the object's teleports.</param>
        /// <param name="contact">Whether the server has the object on the ground. An object in the air is left to fall by itself.</param>
        /// <returns>Whether the position was used.</returns>
        public bool MoveOrTeleport(in WorldPosition pos, int teleportTimestamp, bool contact)
        {
            // retail: CPhysicsObj::MoveOrTeleport

            // from before the last teleport that is known of
            if (IsNewer(teleportTimestamp, UpdateTimes[(int)PhysicsTimeStamp.Teleport]))
                return false;

            if (NewerEvent(PhysicsTimeStamp.Teleport, teleportTimestamp) || CurCell == null)
            {
                TeleportHook();

                SetPosition(new SetPosition(pos, SetPositionFlags.Teleport | SetPositionFlags.Slide | SetPositionFlags.SendPositionEvent));

                return true;
            }

            if (!contact)
                return false;

            if (PlayerDistance >= 96.0f)
            {
                if (PositionManager != null)
                    PositionManager.StopInterpolating();

                SetPositionSimple(pos, true);
            }
            else
                InterpolateTo(pos, IsMovingTo());

            return true;
        }

        /// <summary>
        /// The server says what state the object is in.
        /// </summary>
        public bool SetState(PhysicsState newState, bool sendEvent)
        {
            // retail: CPhysicsObj::set_state. Its lights are for the eye: here the bit is all there is to them.
            var changed = newState ^ State;

            State = newState;

            if ((changed & PhysicsState.NoDraw) != 0)
                SetNoDraw((State & PhysicsState.NoDraw) != 0, false);

            if ((changed & PhysicsState.Hidden) != 0)
                SetHidden((State & PhysicsState.Hidden) != 0, false);

            return true;
        }

        public bool SetNoDraw(bool noDraw, bool sendEvent)
        {
            // retail: CPhysicsObj::set_nodraw, without the parts' drawing
            if (noDraw)
                State |= PhysicsState.NoDraw;
            else
                State &= ~PhysicsState.NoDraw;

            return true;
        }

        /// <summary>
        /// Hides the object or shows it again. A hidden object collides with nothing, and neither it nor what it carries is drawn.
        /// </summary>
        public void SetHidden(bool hidden, bool sendEvent)
        {
            // retail: CPhysicsObj::set_hidden, without the scripts and the cell's drawing lists
            if (hidden)
            {
                State |= PhysicsState.Hidden;

                if (Children != null)
                {
                    foreach (var child in Children.Objects)
                        child.State |= PhysicsState.NoDraw;
                }

                if ((State & PhysicsState.ReportCollisions) != 0)
                {
                    ReportCollisionEnd(true);

                    State &= ~PhysicsState.ReportCollisions;
                }

                State |= PhysicsState.IgnoreCollisions;
            }
            else
            {
                State &= ~PhysicsState.Hidden;

                if (Children != null)
                {
                    foreach (var child in Children.Objects)
                        child.State &= ~PhysicsState.NoDraw;
                }

                State &= ~PhysicsState.IgnoreCollisions;

                if ((State & PhysicsState.ReportCollisions) == 0)
                {
                    State |= PhysicsState.ReportCollisions;

                    ReportCollisionStart();
                }
            }

            if (PartArray != null)
                PartArray.HandleEnterWorld();
        }

        /// <summary>
        /// The server's word on a movement of the object has come: says whether it is to be used, and notes whose movement it is. A
        /// host calls it before one of the Apply methods below.<para />
        /// The word is not used when it is no newer than the last one, when the server's count of the times it took control of the
        /// object is behind the known one, or when it is the own movement of the world's player coming back from the server.
        /// </summary>
        /// <param name="autonomous">Whether the object's player made the movement, as the server says.</param>
        /// <returns>Whether the movement is to be applied. When the object is the world's player, the server has then taken control of it,
        /// which a command interpreter is told (<c>LoseControlToServer</c>).</returns>
        public bool AcceptMovement(int movementTimestamp, int serverControlTimestamp, bool autonomous)
        {
            // retail: CPhysics::SetObjectMovement
            if (!NewerEvent(PhysicsTimeStamp.Movement, movementTimestamp))
                return false;

            if (IsNewer(serverControlTimestamp, UpdateTimes[(int)PhysicsTimeStamp.ServerControlledMove]))
                return false;

            UpdateTimes[(int)PhysicsTimeStamp.ServerControlledMove] = serverControlTimestamp;

            if (autonomous && ReferenceEquals(this, World.PlayerObject))
                return false;

            // decides whether the object goes by the motions asked of it or by the ones the server gives
            LastMoveWasAutonomous = autonomous;

            return true;
        }

        /// <summary>
        /// The server says what the object is doing: its stance and the motions it is in.
        /// </summary>
        /// <param name="style">The stance.</param>
        /// <param name="stickyObjectId">The object it stays at, or 0.</param>
        public void ApplyInterpretedMovement(uint style, InterpretedMotionState state, uint stickyObjectId, bool standingLongJump)
        {
            // retail: MovementManager::unpack_movement, movement type 0
            var manager = BeginServerMovement(style);

            manager.MoveToInterpretedState(state);

            if (stickyObjectId != 0)
                StickToObject(stickyObjectId);

            manager.MotionInterpreter.StandingLongJump = standingLongJump;
        }

        /// <summary>
        /// The server says that the object goes to another object.
        /// </summary>
        /// <param name="lastKnown">Where the server has the other object: the object goes there when this world does not hold the other.</param>
        /// <param name="runRate">The object's run rate, which the server sends with a move.</param>
        public void ApplyMoveToObject(uint style, uint objectId, in WorldPosition lastKnown, in MovementParameters movementParams, float runRate)
        {
            // retail: MovementManager::unpack_movement, movement type 6
            var manager = BeginServerMovement(style);

            manager.MotionInterpreter.MyRunRate = runRate;

            var target = World.GetObject(objectId);

            if (target != null)
                MoveToObject(target, movementParams);
            else
                manager.MoveToManager.MoveToPosition(lastKnown, movementParams);
        }

        /// <summary>
        /// The server says that the object goes to a place.
        /// </summary>
        public void ApplyMoveToPosition(uint style, in WorldPosition pos, in MovementParameters movementParams, float runRate)
        {
            // retail: MovementManager::unpack_movement, movement type 7
            var manager = BeginServerMovement(style);

            manager.MotionInterpreter.MyRunRate = runRate;
            manager.MoveToManager.MoveToPosition(pos, movementParams);
        }

        /// <summary>
        /// The server says that the object turns to another object.
        /// </summary>
        /// <param name="heading">The heading the server gives: the object turns to it when this world does not hold the other.</param>
        public void ApplyTurnToObject(uint style, uint objectId, float heading, in MovementParameters movementParams)
        {
            // retail: MovementManager::unpack_movement, movement type 8
            var manager = BeginServerMovement(style);

            var target = World.GetObject(objectId);

            if (target != null)
            {
                TurnToObject(target, movementParams);
                return;
            }

            var toHeading = movementParams;

            toHeading.DesiredHeading = heading;

            manager.MoveToManager.TurnToHeading(toHeading);
        }

        /// <summary>
        /// The server says that the object turns to a heading.
        /// </summary>
        public void ApplyTurnToHeading(uint style, in MovementParameters movementParams)
        {
            // retail: MovementManager::unpack_movement, movement type 9
            var manager = BeginServerMovement(style);

            manager.MoveToManager.TurnToHeading(movementParams);
        }

        // retail: CPhysicsObj::unpack_movement, and what MovementManager::unpack_movement does before it looks at the kind of movement
        private MovementManager BeginServerMovement(uint style)
        {
            MakeMovementManager(false);

            CancelMoveTo();
            UnstickFromObject();

            var minterp = MovementManager.MotionInterpreter;

            if (minterp.InterpretedState.CurrentStyle != style)
                minterp.DoMotion(style, new MovementParameters());

            return MovementManager;
        }

        // retail: CPhysicsObj::update_object
        private bool UpdateObjectAsClient()
        {
            var player = World.PlayerObject;

            if (player != null)
            {
                PlayerVector = player.Position.GetOffset(Position);
                PlayerDistance = PlayerVector.Length();

                // far from the player nothing moves
                if (PlayerDistance > 96.0f)
                    TransientState &= ~TransientStateFlags.Active;
                else
                    SetActive(true);
            }

            PhysicsTimerCurrentTime = UpdateTime;

            var quantum = World.CurrentTime - UpdateTime;

            // no time has passed, or too much to catch up with: the time is dropped
            if (quantum <= PhysicsGlobals.Epsilon || quantum > PhysicsGlobals.HugeQuantum)
            {
                UpdateTime = World.CurrentTime;
                return false;
            }

            if (quantum <= PhysicsGlobals.MaxQuantum)
            {
                PhysicsTimerCurrentTime += quantum;
                StepAsClient(quantum);
            }
            else
            {
                do
                {
                    PhysicsTimerCurrentTime += PhysicsGlobals.MaxQuantum;
                    StepAsClient(PhysicsGlobals.MaxQuantum);
                    quantum -= PhysicsGlobals.MaxQuantum;
                }
                while (quantum > PhysicsGlobals.MaxQuantum);

                // a rest too short for a step waits for the next update
                if (quantum > PhysicsGlobals.MinQuantum)
                {
                    PhysicsTimerCurrentTime += quantum;
                    StepAsClient(quantum);
                }
            }

            UpdateTime = PhysicsTimerCurrentTime;

            return true;
        }

        /// <summary>
        /// Moves a static object's own animation and scripts on to the time of the world. A static object is not updated as others are.
        /// </summary>
        // retail: CPhysicsObj::animate_static_object
        internal void AnimateStaticObject()
        {
            if (CurCell == null)
                return;

            PhysicsTimerCurrentTime = World.CurrentTime;

            var quantum = World.CurrentTime - UpdateTime;

            if (quantum > PhysicsGlobals.Epsilon)
            {
                // a time too short for a step waits for the next call
                if (quantum < PhysicsGlobals.MinQuantum)
                    return;

                // more than two seconds are dropped. Up to that the time is one step: it is not cut into tenths of a second
                if (quantum <= PhysicsGlobals.HugeQuantum && PartArray != null)
                {
                    if ((State & PhysicsState.HasDefaultAnim) != 0)
                    {
                        // the animation moves the parts and not the object
                        var unused = WorldFrame.Identity;

                        PartArray.Update(quantum, ref unused);

                        // retail turns the object by its whole turn rate at each step, however long the step
                        Position.Frame.GRotate(Omega);

                        if ((State & PhysicsState.ParticleEmitter) == 0 && ((State & PhysicsState.HasPhysicsBSP) != 0 || World.UpdateAllParts))
                            PartArray.SetFrame(Position.Frame);

                        UpdateChildrenInternal();
                    }

                    if ((State & PhysicsState.HasDefaultScript) != 0 && scriptManager != null)
                        scriptManager.UpdateScripts();

                    ProcessHooks();
                }
            }

            UpdateTime = World.CurrentTime;
        }

        // retail: CPhysicsObj::UpdateObjectInternal, whose end goes on with the scripts, for an object at rest too
        private void StepAsClient(double quantum)
        {
            UpdateObjectInternal(quantum);

            if (scriptManager != null)
                scriptManager.UpdateScripts();
        }
    }
}
