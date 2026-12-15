using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What an object knows of the object it watches, as that object last told it.
    /// </summary>
    public sealed class TargetInfo
    {
        public uint ContextId;
        public uint ObjectId;

        /// <summary>
        /// How far the watched object has to move before it tells again.
        /// </summary>
        public float Radius;

        /// <summary>
        /// How many seconds ahead the watched object places itself when it tells where it is.
        /// </summary>
        public double Quantum;

        public WorldPosition TargetPosition;
        public WorldPosition InterpolatedPosition;
        public Vector3 InterpolatedHeading;
        public Vector3 Velocity;
        public TargetStatus Status;
        public double LastUpdateTime;

        public TargetInfo()
        {
        }

        public TargetInfo(uint contextId, uint objectId, float radius, double quantum, double currentTime)
        {
            ContextId = contextId;
            ObjectId = objectId;
            Radius = radius;
            Quantum = quantum;
            LastUpdateTime = currentTime;
        }

        public TargetInfo(TargetInfo info)
        {
            ContextId = info.ContextId;
            ObjectId = info.ObjectId;
            Radius = info.Radius;
            Quantum = info.Quantum;
            TargetPosition = info.TargetPosition;
            InterpolatedPosition = info.InterpolatedPosition;
            InterpolatedHeading = info.InterpolatedHeading;
            Velocity = info.Velocity;
            Status = info.Status;
            LastUpdateTime = info.LastUpdateTime;
        }
    }
}
