using System;
using System.Numerics;

namespace ACE.Physics.Common
{
    public struct Ray
    {
        public Vector3 Point;
        public Vector3 Dir;
        public float Length;

        public Ray(Vector3 point, Vector3 dir, float length)
        {
            Point = point;
            Dir = dir;
            Length = length;
        }

        /// <summary>
        /// A ray from a point along an offset. When the two are within the tolerance of each other on every axis, the ray is left empty.
        /// </summary>
        public Ray(Vector3 startPoint, Vector3 offset)
        {
            Point = default;
            Dir = default;
            Length = 0;

            if (Math.Abs(offset.X - startPoint.X) > PhysicsGlobals.Epsilon ||
                Math.Abs(offset.Y - startPoint.Y) > PhysicsGlobals.Epsilon ||
                Math.Abs(offset.Z - startPoint.Z) > PhysicsGlobals.Epsilon)
            {
                Length = (float)Math.Sqrt(offset.X * offset.X + offset.Y * offset.Y + offset.Z * offset.Z);

                var invLength = 1.0f / Length;

                Point = startPoint;
                Dir = new Vector3(offset.X * invLength, offset.Y * invLength, offset.Z * invLength);
            }
        }
    }
}
