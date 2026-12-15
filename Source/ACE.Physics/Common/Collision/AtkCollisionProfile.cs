using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What a missile learns about the object it has hit.
    /// </summary>
    public sealed class AtkCollisionProfile : ObjCollisionProfile
    {
        public int Part;

        /// <summary>
        /// Where on the target the missile struck.
        /// </summary>
        public Quadrant Location;

        public AtkCollisionProfile()
        {
        }

        public AtkCollisionProfile(uint id, int part, Quadrant location)
        {
            Id = id;
            Part = part;
            Location = location;
        }
    }
}
