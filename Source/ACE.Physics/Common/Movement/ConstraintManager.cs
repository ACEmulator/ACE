using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Holds an object near a place: its steps shorten as it nears the largest distance, and stop there.
    /// A client holds its own character so, near the place the server last confirmed.
    /// </summary>
    public sealed class ConstraintManager
    {
        public readonly PhysicsObj PhysicsObj;

        public bool IsConstrained;
        public float ConstraintPosOffset;
        public WorldPosition ConstraintPos;
        public float ConstraintDistanceStart;
        public float ConstraintDistanceMax;

        public ConstraintManager(PhysicsObj obj)
        {
            PhysicsObj = obj;
        }

        public void ConstrainTo(in WorldPosition position, float startDistance, float maxDistance)
        {
            IsConstrained = true;

            ConstraintPos = position;
            ConstraintDistanceStart = startDistance;
            ConstraintDistanceMax = maxDistance;
            ConstraintPosOffset = position.Distance(PhysicsObj.Position);
        }

        public bool IsFullyConstrained()
        {
            return ConstraintDistanceMax * 0.9f < ConstraintPosOffset;
        }

        public void Unconstrain()
        {
            IsConstrained = false;
        }

        public void AdjustOffset(ref WorldFrame offset, double quantum)
        {
            if (!IsConstrained)
                return;

            if ((PhysicsObj.TransientState & TransientStateFlags.Contact) != 0)
            {
                if (ConstraintPosOffset < ConstraintDistanceMax)
                {
                    if (ConstraintPosOffset > ConstraintDistanceStart)
                        offset.Origin *= (ConstraintDistanceMax - ConstraintPosOffset) / (ConstraintDistanceMax - ConstraintDistanceStart);
                }
                else
                    offset.Origin = Vector3.Zero;
            }

            // retail: ConstraintManager::adjust_offset. The leash measures how far the object has gone since the server's last word.
            // (ACE.Server's physics set the offset here where the client adds to it. Nothing on a server constrains an object.)
            ConstraintPosOffset += offset.Origin.Length();
        }
    }
}
