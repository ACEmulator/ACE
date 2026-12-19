using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// One step of a move to a place or an object: a turn to a heading, or the walk there.
    /// </summary>
    public readonly struct MovementNode
    {
        public readonly MovementType Type;
        public readonly float Heading;

        public MovementNode(MovementType type, float heading = 0.0f)
        {
            Type = type;
            Heading = heading;
        }
    }
}
