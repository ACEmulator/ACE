using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A request to the movement manager: a motion to make or to stop, or a place or an object to move or to turn to.
    /// </summary>
    public struct MovementStruct
    {
        public MovementType Type;
        public uint Motion;
        public uint ObjectId;
        public uint TopLevelId;
        public WorldPosition Position;
        public float Radius;
        public float Height;
        public MovementParameters Params;

        public MovementStruct(MovementType type)
        {
            this = default;
            Type = type;
        }

        public MovementStruct(MovementType type, uint motion, in MovementParameters movementParams)
        {
            this = default;
            Type = type;
            Motion = motion;
            Params = movementParams;
        }
    }
}
