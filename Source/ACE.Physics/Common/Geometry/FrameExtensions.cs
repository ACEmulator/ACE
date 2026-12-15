using System;

using ACE.Entity;

namespace ACE.Physics.Common
{
    public static class FrameExtensions
    {
        public static WorldFrame ToWorldFrame(this DatLoader.Entity.Frame frame)
        {
            return new WorldFrame(frame.Origin, frame.Orientation);
        }

        /// <summary>
        /// Physics' test for "the same frame": the origins are within the tolerance on each axis.<para />
        /// The orientations are not compared. The code this comes from subtracts the other frame's orientation from itself, which fails only for NaN,
        /// and whether an object counts as moved depends on that. So a turn on the spot is "the same frame".
        /// </summary>
        public static bool IsSamePlace(this in WorldFrame frame, in WorldFrame other)
        {
            var originEpsilonEqual = Math.Abs(other.Origin.X - frame.Origin.X) <= PhysicsGlobals.Epsilon &&
                Math.Abs(other.Origin.Y - frame.Origin.Y) <= PhysicsGlobals.Epsilon &&
                Math.Abs(other.Origin.Z - frame.Origin.Z) <= PhysicsGlobals.Epsilon;

            if (!originEpsilonEqual)
                return false;

            return !float.IsNaN(other.Orientation.X) && !float.IsNaN(other.Orientation.Y) && !float.IsNaN(other.Orientation.Z) && !float.IsNaN(other.Orientation.W);
        }

        /// <summary>
        /// The same cell, and <see cref="IsSamePlace(in WorldFrame, in WorldFrame)"/> for the frames.
        /// </summary>
        public static bool IsSamePlace(this in WorldPosition position, in WorldPosition other)
        {
            return position.Cell == other.Cell && position.Frame.IsSamePlace(other.Frame);
        }
    }
}
