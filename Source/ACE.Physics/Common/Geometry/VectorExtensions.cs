using System;
using System.Numerics;

namespace ACE.Physics.Common
{
    public static class VectorExtensions
    {
        public static float Dot2D(this Vector3 a, Vector3 b)
        {
            return a.X * b.X + a.Y * b.Y;
        }

        public static bool IsValid(this Vector3 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z);
        }

        public static double Length2D(this Vector3 v)
        {
            return new Vector2(v.X, v.Y).Length();
        }

        public static double LengthSquared2D(this Vector3 v)
        {
            return v.X * v.X + v.Y * v.Y;
        }

        /// <summary>
        /// The compass heading in degrees of a direction, or 0 when it has none on the ground.
        /// </summary>
        public static float GetHeading(this Vector3 v)
        {
            var normal = new Vector3(v.X, v.Y, 0);

            if (NormalizeCheckSmall(ref normal))
                return 0.0f;

            return (450.0f - ((float)Math.Atan2(normal.Y, normal.X)).ToDegrees()) % 360.0f;
        }

        /// <summary>
        /// Makes a vector of unit length, unless it is too short to have a direction.
        /// </summary>
        /// <returns>True when it was too short, and is left as it was.</returns>
        public static bool NormalizeCheckSmall(ref Vector3 v)
        {
            var dist = v.Length();

            if (dist < PhysicsGlobals.Epsilon)
                return true;

            v *= 1.0f / dist;
            return false;
        }

        public static bool IsZero(Vector3 v)
        {
            return Math.Abs(v.X) < PhysicsGlobals.Epsilon &&
                   Math.Abs(v.Y) < PhysicsGlobals.Epsilon &&
                   Math.Abs(v.Z) < PhysicsGlobals.Epsilon;
        }
    }
}
