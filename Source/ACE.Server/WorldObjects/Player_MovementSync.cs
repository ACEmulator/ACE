using System;
using System.Threading;

using ACE.Entity.Enum;
using ACE.Server.Entity.Actions;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.Physics.Common;

namespace ACE.Server.WorldObjects
{
    partial class Player
    {
        private PlayerMovement playerMovement;
        private PlayerMovement MovementForObservers => LazyInitializer.EnsureInitialized(ref playerMovement);

        private bool CanDeferMovement => PhysicsObj != null && !Teleporting && !IsLoggingOut && !PKLogout &&
            !IsDestroyed && !IsJumping && !Visibility && Cloaked != true && !IsDead;

        private void ForgetPlayerMovement()
        {
            var updates = playerMovement;
            if (updates != null)
            {
                lock (updates)
                    updates.Clear();
            }
        }

        private void PublishPlayerMotion(MovementData data)
        {
            var updates = MovementForObservers;
            lock (updates)
            {
                var original = new GameMessageUpdateMotion(this, data);
                if (!CanDeferMovement || data.MotionFlags != MotionFlags.None)
                {
                    updates.Clear();
                    EnqueueBroadcast(original);
                    return;
                }
                if (!GameMessageUpdateMotion.IsPlayerLocomotion(data))
                {
                    // An emote supersedes locomotion but not the last public position.
                    updates.ClearMotion();
                    EnqueueBroadcast(original);
                    return;
                }

                // Preserve the originating player's existing echo and sequence allocation.
                Session.Network.EnqueueSend(original);
                updates.Publish(this, VisibilityUpdate.Motion, original, data);
            }
        }

        private void PublishPlayerPosition(bool broadcast)
        {
            var updates = MovementForObservers;
            lock (updates)
            {
                var original = new GameMessageUpdatePosition(this);
                if (!broadcast)
                {
                    Session.Network.EnqueueSend(original);
                    updates.RecordPrivatePosition(this);
                    return;
                }

                if (!CanDeferMovement)
                {
                    updates.Clear();
                    EnqueueBroadcast(original);
                }
                else
                {
                    Session.Network.EnqueueSend(original);
                    updates.Publish(this, VisibilityUpdate.Position, original, null);
                }
                LastUpdatePosition = DateTime.UtcNow;
            }
        }

        internal void ResumePlayerMovement(Player observer, bool subjectMoved)
        {
            var updates = playerMovement;
            if (updates == null || observer == this)
                return;

            if (subjectMoved)
            {
                // Physics enters the new cell before the player position is committed.
                var subjectInstance = PhysicsObj;
                var observerInstance = observer.PhysicsObj;
                EnqueueAction(new ActionEventDelegate(() =>
                {
                    if (ReferenceEquals(subjectInstance, PhysicsObj) && ReferenceEquals(observerInstance, observer.PhysicsObj))
                        updates.Resume(this, observer);
                }));
            }
            else
                updates.Resume(this, observer);
        }

        private sealed class PlayerMovement
        {
            private byte[] position;
            private byte[] motion;
            private ushort instance, teleport, force, control, positionSequence, motionSequence;

            private static ushort Current(Player player, SequenceType type) =>
                ((UShortSequence)player.Sequences.GetSequence(type, 0)).CurrentValue;

            public void Clear() => position = motion = null;
            public void ClearMotion() => motion = null;

            // A throttled self echo is never a public snapshot. It can advance the
            // position counter without superseding the last broadcast to witnesses.
            public void RecordPrivatePosition(Player player)
            {
                if (position == null)
                    return;

                var current = Current(player, SequenceType.ObjectPosition);
                if (current == unchecked((ushort)(positionSequence + 1)))
                    positionSequence = current;
                else
                    position = null;
            }

            private void Validate(Player player)
            {
                if (position == null && motion == null)
                    return;

                if (instance != Current(player, SequenceType.ObjectInstance) ||
                    teleport != Current(player, SequenceType.ObjectTeleport) ||
                    force != Current(player, SequenceType.ObjectForcePosition))
                    Clear();

                if (position != null && positionSequence != Current(player, SequenceType.ObjectPosition))
                    position = null;

                if (motion != null && (motionSequence != Current(player, SequenceType.ObjectMovement) ||
                    control != Current(player, SequenceType.ObjectServerControl)))
                    motion = null;
            }

            public void Publish(Player player, VisibilityUpdate channel, GameMessage original, MovementData data)
            {
                Validate(player);
                GameMessage outgoing = null;
                var saved = false;
                foreach (var obj in player.PhysicsObj.ObjMaint.KnownPlayerSnapshot)
                {
                    if (obj.WeenieObj.WorldObject is not Player observer)
                        continue;

                    if (observer == player || observer.PhysicsObj == null || !ReferenceEquals(observer.Session.Player, observer))
                        continue;

                    var send = observer.ObjMaint.RouteVisibilityUpdate(player.PhysicsObj, channel, out var deferred, out var missed);
                    if (!deferred && send == VisibilityUpdate.None)
                        continue;

                    outgoing ??= original is GameMessageUpdateMotion update
                        ? update.ForPlayerObserver(data, player.stance) : original;

                    if (deferred && !saved)
                    {
                        instance = Current(player, SequenceType.ObjectInstance);
                        teleport = Current(player, SequenceType.ObjectTeleport);
                        force = Current(player, SequenceType.ObjectForcePosition);
                        if (channel == VisibilityUpdate.Position)
                        {
                            position = outgoing.Data.ToArray();
                            positionSequence = Current(player, SequenceType.ObjectPosition);
                        }
                        else
                        {
                            motion = outgoing.Data.ToArray();
                            motionSequence = Current(player, SequenceType.ObjectMovement);
                            control = Current(player, SequenceType.ObjectServerControl);
                        }
                        saved = true;
                    }
                    if (send != VisibilityUpdate.None)
                        Deliver(observer, missed, channel, outgoing);
                }
            }

            public void Resume(Player player, Player observer)
            {
                lock (this)
                {
                    if (player.PhysicsObj == null || observer.PhysicsObj == null ||
                        !ReferenceEquals(player.Session.Player, player) || !ReferenceEquals(observer.Session.Player, observer) || observer.IsLoggingOut)
                        return;

                    var missed = observer.ObjMaint.RouteVisibilityUpdate(player.PhysicsObj, VisibilityUpdate.None, out _, out _);
                    if (missed == VisibilityUpdate.None || !player.CanDeferMovement)
                        return;

                    Validate(player);
                    Deliver(observer, missed, VisibilityUpdate.None, null);
                }
            }

            private void Deliver(Player observer, VisibilityUpdate missed, VisibilityUpdate channel, GameMessage current)
            {
                if (channel == VisibilityUpdate.Position)
                    observer.Session.Network.EnqueueSend(current);
                else if ((missed & VisibilityUpdate.Position) != 0 && position != null)
                    observer.Session.Network.EnqueueSend(new SavedUpdate(GameMessageOpcode.UpdatePosition, position));

                if (channel == VisibilityUpdate.Motion)
                    observer.Session.Network.EnqueueSend(current);
                else if ((missed & VisibilityUpdate.Motion) != 0 && motion != null)
                    observer.Session.Network.EnqueueSend(new SavedUpdate(GameMessageOpcode.Motion, motion));
            }

            private sealed class SavedUpdate : GameMessage
            {
                public SavedUpdate(GameMessageOpcode opcode, byte[] bytes)
                    : base(opcode, GameMessageGroup.SmartboxQueue, bytes.Length)
                {
                    Writer.Write(bytes, sizeof(uint), bytes.Length - sizeof(uint));
                }
            }
        }
    }
}
