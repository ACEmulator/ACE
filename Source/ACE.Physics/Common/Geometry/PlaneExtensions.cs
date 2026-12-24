using System;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

using Plane = System.Numerics.Plane;

namespace ACE.Physics.Common
{
    public static class PlaneExtensions
    {
        /// <summary>
        /// A plane given against one position, in the landblock space of another.
        /// </summary>
        public static Plane LocalToGlobal(in WorldPosition to, in WorldPosition from, Plane localPlane)
        {
            var normal = from.Frame.LocalToGlobalVec(localPlane.Normal);
            var dist = to.LocalToGlobal(from, localPlane.Normal * -localPlane.D);

            return new Plane(normal, -Vector3.Dot(normal, dist));
        }

        public static Side GetSide(this Plane plane, Vector3 p, float bias = 0.0f)
        {
            var dist = Vector3.Dot(plane.Normal, p) + plane.D + bias;

            var side = Side.Front;

            if (dist <= PhysicsGlobals.Epsilon)
                side = dist < -PhysicsGlobals.Epsilon ? Side.Behind : Side.Close;

            return side;
        }

        /// <summary>
        /// Moves a point up or down onto the plane. A plane that stands upright leaves it.
        /// </summary>
        public static void SnapToPlane(this Plane p, ref Vector3 offset)
        {
            if (Math.Abs(p.Normal.Z) <= PhysicsGlobals.Epsilon)
                return;

            offset.Z = -(offset.Dot2D(p.Normal) + p.D) * (1.0f / p.Normal.Z) - 1.0f / p.Normal.Z * -p.D;
        }

        /// <summary>
        /// How far along a ray the plane is. The time is written even when it lies behind the ray's start.
        /// </summary>
        /// <returns>False when the ray runs along the plane, or meets it behind its start.</returns>
        public static bool ComputeTimeOfIntersection(this Plane p, in Ray ray, ref float time)
        {
            var angle = Vector3.Dot(ray.Dir, p.Normal);

            if (Math.Abs(angle) < PhysicsGlobals.Epsilon)
                return false;

            time = (Vector3.Dot(ray.Point, p.Normal) + p.D) * (-1.0f / angle);

            return time >= 0.0f;
        }

        public static Sidedness IntersectBox(this Plane p, in BBox box)
        {
            Sidedness result;

            var dist = Vector3.Dot(box.Min, p.Normal) + p.D;

            if (dist <= PhysicsGlobals.Epsilon)
            {
                if (dist >= -PhysicsGlobals.Epsilon)
                    return Sidedness.Crossing;
                else
                    result = Sidedness.Negative;
            }
            else
                result = Sidedness.Positive;

            Span<Vector3> corners = stackalloc Vector3[BBox.CornerCount];
            box.GetCorners(corners);

            // the cast is the client's: a side's number is read as a sidedness, and the two agree for front and behind
            foreach (var corner in corners)
            {
                if (result != (Sidedness)GetSide(p, corner, PhysicsGlobals.Epsilon))
                    return Sidedness.Crossing;
            }

            return result;
        }

        /// <summary>
        /// Puts a point's height on the plane.
        /// </summary>
        /// <returns>False for a plane that stands upright, which leaves the point.</returns>
        public static bool SetHeight(this Plane p, ref Vector3 v)
        {
            if (Math.Abs(p.Normal.Z) <= PhysicsGlobals.Epsilon)
                return false;

            v.Z = -((v.Y * p.Normal.Y + v.X * p.Normal.X + p.D) / p.Normal.Z);

            return true;
        }
    }
}
