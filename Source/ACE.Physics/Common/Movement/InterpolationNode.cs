using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A place an object is to be brought to, or a jump or a velocity it is to take on the way.
    /// </summary>
    public struct InterpolationNode
    {
        public InterpolationNodeType Type;
        public WorldPosition Position;
        public Vector3 Velocity;
        public float Extent;

        public InterpolationNode(InterpolationNodeType type, in WorldPosition position)
        {
            Type = type;
            Position = position;
            Velocity = default;
            Extent = 0;
        }
    }
}
