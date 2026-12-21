using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A request to put an object at a place.
    /// </summary>
    public sealed class SetPosition
    {
        public const int DefaultNumTries = 20;

        public WorldPosition Pos;
        public SetPositionFlags Flags;

        /// <summary>
        /// How far around the place the scattered tries may land.
        /// </summary>
        public float RadX;
        public float RadY;

        /// <summary>
        /// How many scattered places are tried.
        /// </summary>
        public int NumTries;

        public SetPosition()
        {
        }

        public SetPosition(in WorldPosition pos, SetPositionFlags flags)
        {
            Pos = pos;
            Flags = flags;
        }

        public SetPosition(in WorldPosition pos, SetPositionFlags flags, float radius)
        {
            Pos = pos;
            Flags = flags;
            RadX = radius;
            RadY = radius;
            NumTries = DefaultNumTries;
        }
    }
}
