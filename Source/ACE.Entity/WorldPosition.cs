using System;
using System.Numerics;

using ACE.Entity.Enum;

namespace ACE.Entity
{
    /// <summary>
    /// A place in the world, and the way that something there faces: a cell, and a frame within the cell's landblock.<para />
    /// It is the one position that messages and physics share, and it is a value: assigning it copies it. <see cref="Position"/> is the server's object.<para />
    /// The arithmetic is the game client's, and every result is kept bit for bit (see <see cref="WorldFrame"/>).
    /// </summary>
    public struct WorldPosition : IEquatable<WorldPosition>
    {
        /// <summary>
        /// The length of a landblock's side, in metres.
        /// </summary>
        public const float LandblockLength = 192f;

        private const float Epsilon = 0.0002f;

        private const float ThresholdMed = 1.0f / 3.0f;
        private const float ThresholdHigh = 2.0f / 3.0f;

        /// <summary>
        /// The landblock in the high 16 bits, and the cell within it in the low 16.
        /// </summary>
        public uint Cell;

        /// <summary>
        /// The origin is in metres from the landblock's south-west corner.
        /// </summary>
        public WorldFrame Frame;

        public WorldPosition(uint cell, WorldFrame frame)
        {
            Cell = cell;
            Frame = frame;
        }

        public WorldPosition(uint cell, Vector3 origin, Quaternion orientation)
        {
            Cell = cell;
            Frame = new WorldFrame(origin, orientation);
        }

        /// <summary>
        /// Whether this is a place at all. An object that is carried, worn or in a pack has no place of its own, and its cell is 0.
        /// </summary>
        public readonly bool IsInWorld => Cell != 0;

        /// <summary>
        /// Whether the cell is one inside a building or a dungeon. The outdoor cells of a landblock are numbered 1 to 64.
        /// </summary>
        public readonly bool IsIndoors => (Cell & 0xFFFF) >= 0x100;

        public readonly uint Landblock => Cell >> 16;

        public readonly uint LandblockX => Cell >> 24;

        public readonly uint LandblockY => (Cell >> 16) & 0xFF;

        /// <summary>
        /// How far the landblock of one cell lies from the landblock of another, corner to corner.
        /// </summary>
        public static Vector3 GetBlockOffset(uint cellFrom, uint cellTo)
        {
            if (cellFrom >> 16 == cellTo >> 16)
                return Vector3.Zero;

            var x = (int)(cellTo >> 24) - (int)(cellFrom >> 24);
            var y = (int)((cellTo >> 16) & 0xFF) - (int)((cellFrom >> 16) & 0xFF);

            return new Vector3(x * LandblockLength, y * LandblockLength, 0.0f);
        }

        /// <summary>
        /// A point given against <paramref name="pos"/>, in this position's own space.
        /// </summary>
        public readonly Vector3 LocalToLocal(in WorldPosition pos, Vector3 point)
        {
            var cellOffset = pos.Frame.LocalToGlobal(point);
            var blockOffset = GetBlockOffset(Cell, pos.Cell);

            return Frame.GlobalToLocal(blockOffset + cellOffset);
        }

        public readonly Vector3 LocalToGlobal(Vector3 point)
        {
            return Frame.LocalToGlobal(point);
        }

        /// <summary>
        /// A point given against <paramref name="pos"/>, in the space of this position's landblock.
        /// </summary>
        public readonly Vector3 LocalToGlobal(in WorldPosition pos, Vector3 point)
        {
            var cellOffset = pos.Frame.LocalToGlobal(point);
            var blockOffset = GetBlockOffset(Cell, pos.Cell);

            return blockOffset + cellOffset;
        }

        public readonly Vector3 LocalToGlobalVec(Vector3 vector)
        {
            return Frame.LocalToGlobalVec(vector);
        }

        public readonly Vector3 GlobalToLocalVec(Vector3 vector)
        {
            return Frame.GlobalToLocalVec(vector);
        }

        /// <summary>
        /// From here to <paramref name="pos"/>, across landblocks.
        /// </summary>
        public readonly Vector3 GetOffset(in WorldPosition pos)
        {
            var blockOffset = GetBlockOffset(Cell, pos.Cell);

            return blockOffset + pos.Frame.Origin - Frame.Origin;
        }

        /// <summary>
        /// From here to a point given against <paramref name="pos"/>.
        /// </summary>
        public readonly Vector3 GetOffset(in WorldPosition pos, Vector3 point)
        {
            var blockOffset = GetBlockOffset(Cell, pos.Cell);

            return blockOffset + pos.LocalToGlobal(point) - Frame.Origin;
        }

        /// <summary>
        /// The distance in metres to another place, across landblocks. It means nothing unless both are places in the world.
        /// </summary>
        public readonly float Distance(in WorldPosition pos)
        {
            return GetOffset(pos).Length();
        }

        public readonly float DistanceSquared(in WorldPosition pos)
        {
            return GetOffset(pos).LengthSquared();
        }

        public readonly float Distance2DSquared(in WorldPosition pos)
        {
            if (Landblock == pos.Landblock)
            {
                var dx = Frame.Origin.X - pos.Frame.Origin.X;
                var dy = Frame.Origin.Y - pos.Frame.Origin.Y;
                return dx * dx + dy * dy;
            }
            else
            {
                var dx = ((int)LandblockX - pos.LandblockX) * 192 + Frame.Origin.X - pos.Frame.Origin.X;
                var dy = ((int)LandblockY - pos.LandblockY) * 192 + Frame.Origin.Y - pos.Frame.Origin.Y;
                return dx * dx + dy * dy;
            }
        }

        /// <summary>
        /// The gap between two upright cylinders. It is negative when they overlap both sideways and in height.
        /// </summary>
        public static double CylinderDistance(float radius, float height, in WorldPosition pos, float otherRadius, float otherHeight, in WorldPosition otherPos)
        {
            var offset = pos.GetOffset(otherPos);
            var reach = offset.Length() - (radius + otherRadius);

            var diffZ = pos.Frame.Origin.Z <= otherPos.Frame.Origin.Z ? otherPos.Frame.Origin.Z - (pos.Frame.Origin.Z + height) :
                pos.Frame.Origin.Z - (otherPos.Frame.Origin.Z + otherHeight);

            if (diffZ > 0 && reach > 0)
                return Math.Sqrt(diffZ * diffZ + reach * reach);
            else if (diffZ < 0 && reach < 0)
                return -Math.Sqrt(diffZ * diffZ + reach * reach);
            else
                return reach;
        }

        /// <summary>
        /// As <see cref="CylinderDistance"/>, without the square root.
        /// </summary>
        public static double CylinderDistanceSq(float radius, float height, in WorldPosition pos, float otherRadius, float otherHeight, in WorldPosition otherPos)
        {
            var offset = pos.GetOffset(otherPos);
            var reach = offset.Length() - (radius + otherRadius);

            var diffZ = pos.Frame.Origin.Z <= otherPos.Frame.Origin.Z ? otherPos.Frame.Origin.Z - (pos.Frame.Origin.Z + height) :
                pos.Frame.Origin.Z - (otherPos.Frame.Origin.Z + otherHeight);

            if (diffZ > 0 && reach > 0)
                return diffZ * diffZ + reach * reach;
            else if (diffZ < 0 && reach < 0)
                return -(diffZ * diffZ + reach * reach);
            else
                return reach * reach;
        }

        public static float CylinderDistanceNoZ(float radius, in WorldPosition pos, float otherRadius, in WorldPosition otherPos)
        {
            var offset = pos.GetOffset(otherPos);

            return offset.Length() - (radius + otherRadius);
        }

        /// <summary>
        /// Where <paramref name="position"/> lies around something of a height that stands here: left or right, front or back, and how high.
        /// </summary>
        public readonly Quadrant DetermineQuadrant(float height, in WorldPosition position)
        {
            var hitpoint = LocalToLocal(position, Vector3.Zero);

            var quadrant = hitpoint.X < 0.0f ? Quadrant.Left : Quadrant.Right;

            quadrant |= hitpoint.Y >= 0.0f ? Quadrant.Front : Quadrant.Back;

            if (hitpoint.Z < height * ThresholdMed)
                quadrant |= Quadrant.Low;
            else if (hitpoint.Z < height * ThresholdHigh)
                quadrant |= Quadrant.Medium;
            else
                quadrant |= Quadrant.High;

            return quadrant;
        }

        /// <summary>
        /// The compass heading in degrees from here to <paramref name="position"/>, or 0 when it is straight above or below.
        /// </summary>
        public readonly float Heading(in WorldPosition position)
        {
            var dir = GetOffset(position);
            dir.Z = 0.0f;

            var length = dir.Length();

            if (length < Epsilon)
                return 0.0f;

            dir *= 1.0f / length;

            return (450.0f - (float)(180.0f / Math.PI * (float)Math.Atan2(dir.Y, dir.X))) % 360.0f;
        }

        /// <summary>
        /// How far this position would have to turn to face <paramref name="position"/>, in degrees.
        /// </summary>
        public readonly float HeadingDiff(in WorldPosition position)
        {
            return Heading(position) - Frame.GetHeading();
        }

        public WorldFrame Subtract(in WorldPosition pos)
        {
            Frame.Subtract(pos.Frame);

            return Frame;
        }

        /// <summary>
        /// Exactly the same cell and floats. Physics compares within a tolerance, in its own code.
        /// </summary>
        public readonly bool Equals(WorldPosition other)
        {
            return Cell == other.Cell && Frame.Equals(other.Frame);
        }

        public override readonly bool Equals(object obj)
        {
            return obj is WorldPosition other && Equals(other);
        }

        public override readonly int GetHashCode()
        {
            return HashCode.Combine(Cell, Frame);
        }

        public static bool operator ==(WorldPosition left, WorldPosition right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(WorldPosition left, WorldPosition right)
        {
            return !left.Equals(right);
        }

        public override readonly string ToString()
        {
            return $"0x{Cell:X8} {Frame}";
        }

        /// <summary>
        /// The cell and the origin, without the orientation.
        /// </summary>
        public readonly string ShortLoc()
        {
            return $"0x{Cell:X8} [{Frame.Origin.X} {Frame.Origin.Y} {Frame.Origin.Z}]";
        }
    }
}
