using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// An object that watches this one, and where this one was when it last told the watcher.
    /// </summary>
    public sealed class TargettedVoyeurInfo
    {
        public readonly uint ObjectId;

        public double Quantum;
        public float Radius;
        public WorldPosition LastSentPosition;

        public TargettedVoyeurInfo(uint objectId, float radius, double quantum)
        {
            ObjectId = objectId;
            Quantum = quantum;
            Radius = radius;
        }
    }
}
