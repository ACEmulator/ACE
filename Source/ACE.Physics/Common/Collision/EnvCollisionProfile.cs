using System.Numerics;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What an object learns when it has run into the ground, a wall, or an object that does not move.
    /// </summary>
    public struct EnvCollisionProfile
    {
        public Vector3 Velocity;

        /// <summary>
        /// Whether the object was already touching the ground before.
        /// </summary>
        public bool MyContact;
    }
}
