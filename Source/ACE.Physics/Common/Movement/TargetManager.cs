using System;
using System.Collections.Generic;
using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Keeps the one object that this object watches, and the objects that watch this one. A watched object tells its watchers
    /// where it is when it has moved far enough, and when it leaves or teleports.
    /// </summary>
    public sealed class TargetManager
    {
        public readonly PhysicsObj PhysicsObj;

        /// <summary>
        /// Whether an object is watched.
        /// </summary>
        public bool HasTarget;

        /// <summary>
        /// The object watched. It holds nothing without one.
        /// </summary>
        public TargetInfo TargetInfo;

        /// <summary>
        /// The watchers of this object by their ids, or null when there has never been one.
        /// </summary>
        public Dictionary<uint, TargettedVoyeurInfo> VoyeurTable;

        public double LastUpdateTime;

        // Telling a watcher may add or remove a watcher, so a round goes over a copy of the table.
        // The copy's array is kept for the next round. A round that starts within a round finds none and makes its own.
        private TargettedVoyeurInfo[] spare;

        public TargetManager(PhysicsObj obj)
        {
            PhysicsObj = obj;
        }

        private double Now => PhysicsObj.World.CurrentTime;

        public void SetTarget(uint contextId, uint objectId, float radius, double quantum)
        {
            ClearTarget();

            if (objectId == 0)
            {
                var failedTargetInfo = new TargetInfo { ContextId = contextId, Status = TargetStatus.TimedOut };

                PhysicsObj.HandleUpdateTarget(failedTargetInfo);
                return;
            }

            TargetInfo = new TargetInfo(contextId, objectId, radius, quantum, Now);
            HasTarget = true;

            var target = PhysicsObj.World.GetObject(objectId);

            if (target != null)
                target.AddVoyeur(PhysicsObj.Id, radius, quantum);
        }

        public void SetTargetQuantum(double quantum)
        {
            if (!HasTarget)
                return;

            TargetInfo.Quantum = quantum;

            var target = PhysicsObj.World.GetObject(TargetInfo.ObjectId);

            if (target == null)
                return;

            target.AddVoyeur(PhysicsObj.Id, TargetInfo.Radius, quantum);
        }

        /// <summary>
        /// Twice a second: gives up on a watched object that has not told of itself for ten seconds, and tells the watchers that are due.
        /// </summary>
        public void HandleTargetting()
        {
            if (Now - LastUpdateTime < 0.5f)
                return;

            if (HasTarget && TargetInfo.Status == TargetStatus.Undefined && TargetInfo.LastUpdateTime + 10.0f < Now)
            {
                TargetInfo.Status = TargetStatus.TimedOut;

                TellOfTarget();
            }

            if (VoyeurTable != null && VoyeurTable.Count > 0)
            {
                var voyeurs = TakeVoyeurs(out var count);

                for (var i = 0; i < count; i++)
                    CheckAndUpdateVoyeur(voyeurs[i]);

                ReturnVoyeurs(voyeurs, count);
            }

            LastUpdateTime = Now;
        }

        private TargettedVoyeurInfo[] TakeVoyeurs(out int count)
        {
            count = VoyeurTable.Count;

            var voyeurs = spare;

            spare = null;

            if (voyeurs == null || voyeurs.Length < count)
                voyeurs = new TargettedVoyeurInfo[Math.Max(count, 4)];

            VoyeurTable.Values.CopyTo(voyeurs, 0);

            return voyeurs;
        }

        private void ReturnVoyeurs(TargettedVoyeurInfo[] voyeurs, int count)
        {
            Array.Clear(voyeurs, 0, count);

            spare = voyeurs;
        }

        private void CheckAndUpdateVoyeur(TargettedVoyeurInfo voyeur)
        {
            var newPos = GetInterpolatedPosition(voyeur.Quantum);

            if (newPos.Distance(voyeur.LastSentPosition) > voyeur.Radius)
                SendVoyeurUpdate(voyeur, newPos, TargetStatus.OK);
        }

        /// <summary>
        /// Where the object will be in a while at its present velocity.
        /// </summary>
        public WorldPosition GetInterpolatedPosition(double quantum)
        {
            var pos = PhysicsObj.Position;

            pos.Frame.Origin += PhysicsObj.GetVelocity() * (float)quantum;

            return pos;
        }

        public void ClearTarget()
        {
            if (!HasTarget)
                return;

            var target = PhysicsObj.World.GetObject(TargetInfo.ObjectId);

            if (target != null)
                target.RemoveVoyeur(PhysicsObj.Id);

            HasTarget = false;
            TargetInfo = default;
        }

        // The managers are told with a copy: what they do may clear the target, or set another.
        private void TellOfTarget()
        {
            var told = TargetInfo;

            PhysicsObj.HandleUpdateTarget(told);
        }

        /// <summary>
        /// Tells every watcher that the object has left the world or teleported.
        /// </summary>
        public void NotifyVoyeurOfEvent(TargetStatus status)
        {
            if (VoyeurTable == null || VoyeurTable.Count == 0)
                return;

            var voyeurs = TakeVoyeurs(out var count);

            for (var i = 0; i < count; i++)
                SendVoyeurUpdate(voyeurs[i], PhysicsObj.Position, status);

            ReturnVoyeurs(voyeurs, count);
        }

        /// <summary>
        /// The watched object tells where it is.
        /// </summary>
        public void ReceiveUpdate(in TargetInfo update)
        {
            if (!HasTarget || TargetInfo.ObjectId != update.ObjectId)
                return;

            // what the target tells replaces all but the context this watcher gave
            var contextId = TargetInfo.ContextId;

            TargetInfo = update;
            TargetInfo.ContextId = contextId;

            TargetInfo.LastUpdateTime = Now;
            TargetInfo.InterpolatedHeading = PhysicsObj.Position.GetOffset(TargetInfo.InterpolatedPosition);

            if (VectorExtensions.NormalizeCheckSmall(ref TargetInfo.InterpolatedHeading))
                TargetInfo.InterpolatedHeading = Vector3.UnitZ;

            TellOfTarget();

            if (update.Status == TargetStatus.ExitWorld)
                ClearTarget();
        }

        public void AddVoyeur(uint objectId, float radius, double quantum)
        {
            if (VoyeurTable != null)
            {
                if (VoyeurTable.TryGetValue(objectId, out var existingInfo))
                {
                    existingInfo.Radius = radius;
                    existingInfo.Quantum = quantum;
                    return;
                }
            }
            else
                VoyeurTable = new Dictionary<uint, TargettedVoyeurInfo>();

            var info = new TargettedVoyeurInfo(objectId, radius, quantum);

            VoyeurTable.Add(objectId, info);

            SendVoyeurUpdate(info, PhysicsObj.Position, TargetStatus.OK);
        }

        private void SendVoyeurUpdate(TargettedVoyeurInfo voyeur, in WorldPosition pos, TargetStatus status)
        {
            voyeur.LastSentPosition = pos;

            var info = new TargetInfo(0, PhysicsObj.Id, voyeur.Radius, voyeur.Quantum, Now);

            info.TargetPosition = PhysicsObj.Position;
            info.InterpolatedPosition = pos;
            info.Velocity = PhysicsObj.GetVelocity();
            info.Status = status;

            var voyeurObj = PhysicsObj.World.GetObject(voyeur.ObjectId);

            if (voyeurObj != null)
                voyeurObj.ReceiveTargetUpdate(info);
        }

        public bool RemoveVoyeur(uint objectId)
        {
            if (VoyeurTable == null)
                return false;

            return VoyeurTable.Remove(objectId);
        }
    }
}
