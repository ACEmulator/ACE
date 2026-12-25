using System;
using System.Numerics;
using System.Threading;

using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Physics;
using ACE.Server.Physics.Common;

namespace ACE.Server.WorldObjects
{
    partial class Creature
    {
        internal bool SyncMonsterMovement => IsMonster && this is not Player && this is not Pet &&
            !IsPassivePet && !IsChessPiece && PhysicsObj != null;

        private MonsterMovement movementUpdates;
        private MonsterMovement MovementUpdates => LazyInitializer.EnsureInitialized(ref movementUpdates);

        internal void BroadcastMonsterPosition(bool adminMove)
        {
            var updates = MovementUpdates;
            lock (updates)
            {
                var message = new GameMessageUpdatePosition(this, adminMove);
                if (adminMove || Teleporting)
                {
                    updates.Clear();
                    EnqueueBroadcast(message);
                    return;
                }

                updates.Publish(this, VisibilityUpdate.Position, message, null);
            }
        }

        internal void BroadcastMonsterMotion(Motion motion, float? maxRange)
        {
            var updates = MovementUpdates;
            lock (updates)
            {
                var message = new GameMessageUpdateMotion(this, motion);
                if (maxRange.HasValue || Teleporting || !MonsterMovement.IsLocomotion(motion))
                {
                    // A cast, attack or emote supersedes an earlier destination.
                    updates.ClearMotion();
                    if (maxRange.HasValue)
                        EnqueueBroadcast(message, maxRange.Value);
                    else
                        EnqueueBroadcast(message);
                    return;
                }

                updates.Publish(this, VisibilityUpdate.Motion, message, motion);
            }
        }

        internal void ResumeMovement(Player observer, bool subjectMoved)
        {
            var updates = movementUpdates;
            if (updates == null)
                return;

            if (subjectMoved)
            {
                // enter_cell_server runs inside the physics step, before SyncLocation.
                // A normal F748 sent at the end of that step may already drain the gap.
                var instance = PhysicsObj;
                EnqueueAction(new ActionEventDelegate(() =>
                {
                    if (ReferenceEquals(instance, PhysicsObj))
                        updates.Resume(this, observer);
                }));
            }
            else
                updates.Resume(this, observer);
        }

        private sealed class MonsterMovement
        {
            // Never retain a live stream, path object or target. Copy a published
            // message only when at least one retained observer misses it.
            private byte[] position;
            private byte[] movement;
            private byte[] completion;
            private (uint Cell, Vector3 Origin, Quaternion Rotation, Vector3 Velocity, Placement? Placement, bool Grounded) pose;
            private MovementType type;
            private uint target;

            public void ClearMotion()
            {
                movement = completion = null;
                type = MovementType.Invalid;
            }

            public void Clear()
            {
                ClearMotion();
                position = null;
            }

            public static bool IsLocomotion(Motion motion)
            {
                var state = motion.MotionState;
                if (motion.MotionFlags != 0 || state.Commands?.Count > 0)
                    return false;

                if (motion.MovementType != MovementType.Invalid)
                    return motion.MovementType is MovementType.MoveToObject or MovementType.MoveToPosition
                        or MovementType.TurnToObject or MovementType.TurnToHeading;

                return state.ForwardCommand is MotionCommand.Ready or MotionCommand.Invalid &&
                    state.SidestepCommand == MotionCommand.Invalid && state.TurnCommand == MotionCommand.Invalid &&
                    state.ForwardSpeed == 1 && state.SidestepSpeed == 1 && state.TurnSpeed == 1;
            }

            private static (uint, Vector3, Quaternion, Vector3, Placement?, bool) Pose(Creature monster) =>
                (monster.Location.Cell, monster.Location.Pos, monster.Location.Rotation, monster.PhysicsObj.Velocity,
                    monster.Placement, (monster.PhysicsObj.TransientState & TransientStateFlags.OnWalkable) != 0);

            public void Publish(Creature monster, VisibilityUpdate channel, GameMessage message, Motion motion)
            {
                // A chase can start while visible and end during the gap, with
                // only a position sent in between. Remember even a fully seen start.
                if (motion != null)
                {
                    ClearMotion();
                    type = motion.MovementType;
                    target = motion.TargetGuid.Full;
                }

                bool saved = false;
                foreach (var obj in monster.PhysicsObj.ObjMaint.KnownPlayerSnapshot)
                {
                    if (obj.WeenieObj.WorldObject is not Player observer)
                        continue;

                    if (observer.PhysicsObj == null || (monster.Visibility && !observer.Adminvision))
                        continue;

                    var send = observer.ObjMaint.RouteVisibilityUpdate(monster.PhysicsObj, channel, out var deferred, out var missed);
                    if (deferred && !saved)
                    {
                        if (channel == VisibilityUpdate.Position)
                        {
                            position = message.Data.ToArray();
                            pose = Pose(monster);
                        }
                        else
                            movement = message.Data.ToArray();
                        saved = true;
                    }
                    if (send != VisibilityUpdate.None)
                        Deliver(monster, observer, missed, channel, message);
                }
            }

            public void Resume(Creature monster, Player observer)
            {
                lock (this)
                {
                    if (monster.PhysicsObj == null || observer.PhysicsObj == null || (monster.Visibility && !observer.Adminvision))
                        return;

                    var send = observer.ObjMaint.RouteVisibilityUpdate(monster.PhysicsObj, VisibilityUpdate.None, out _, out _);
                    if (send != VisibilityUpdate.None)
                        Deliver(monster, observer, send, VisibilityUpdate.None, null);
                }
            }

            private void Deliver(Creature monster, Player observer, VisibilityUpdate missed, VisibilityUpdate incoming, GameMessage live)
            {
                if (missed == VisibilityUpdate.None)
                {
                    observer.Session.Network.EnqueueSend(live);
                    return;
                }

                if (monster.IsDestroyed || monster.onDeathEntered || monster.IsDead || monster.Teleporting)
                {
                    if (live != null)
                        observer.Session.Network.EnqueueSend(live);
                    return;
                }

                // Completion can clear IsMoving without broadcasting Ready. Publish
                // one correction for the finished path, shared by returning observers.
                var finished = incoming != VisibilityUpdate.Motion && type != MovementType.Invalid && !StillMoving(monster);
                if (finished && completion == null)
                {
                    var stop = new Motion(monster.CurrentMotionState?.Stance ?? MotionStance.NonCombat, MotionCommand.Ready);
                    completion = new GameMessageUpdateMotion(monster, stop).Data.ToArray();
                }

                // Retail returns position before motion even if the motion was published first.
                if (incoming == VisibilityUpdate.Position)
                    observer.Session.Network.EnqueueSend(live);
                else if (monster.Location != null && (finished || ((missed & VisibilityUpdate.Position) != 0 && position != null)))
                {
                    if (position == null || pose != Pose(monster))
                    {
                        position = new GameMessageUpdatePosition(monster).Data.ToArray();
                        pose = Pose(monster);
                    }
                    observer.Session.Network.EnqueueSend(new SavedMovement(GameMessageOpcode.UpdatePosition, position));
                }

                if (incoming == VisibilityUpdate.Motion)
                    observer.Session.Network.EnqueueSend(live);
                else if (finished)
                    observer.Session.Network.EnqueueSend(new SavedMovement(GameMessageOpcode.Motion, completion));
                else if ((missed & VisibilityUpdate.Motion) != 0 && movement != null)
                    observer.Session.Network.EnqueueSend(new SavedMovement(GameMessageOpcode.Motion, movement));
            }

            private bool StillMoving(Creature monster)
            {
                if (!monster.IsMoving && !monster.PhysicsObj.IsMovingTo())
                    return false;

                if (type is MovementType.MoveToObject or MovementType.TurnToObject)
                {
                    var current = monster.AttackTarget;
                    return current != null && current.Guid.Full == target && !current.IsDestroyed &&
                        !current.Teleporting && (current is not Creature creature || !creature.IsDead);
                }

                return true;
            }

            private sealed class SavedMovement : GameMessage
            {
                public SavedMovement(GameMessageOpcode opcode, byte[] bytes)
                    : base(opcode, GameMessageGroup.SmartboxQueue, bytes.Length)
                {
                    Writer.Write(bytes, sizeof(uint), bytes.Length - sizeof(uint));
                }
            }
        }
    }
}
