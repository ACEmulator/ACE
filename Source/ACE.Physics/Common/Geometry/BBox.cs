using System;
using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A box along the axes.
    /// </summary>
    public struct BBox
    {
        public const int CornerCount = 8;

        public Vector3 Min;
        public Vector3 Max;

        public BBox(Vector3 min, Vector3 max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>
        /// Grows the box to hold a point.
        /// </summary>
        public void AdjustBBox(Vector3 v)
        {
            if (v.X < Min.X) Min.X = v.X;
            if (v.Y < Min.Y) Min.Y = v.Y;
            if (v.Z < Min.Z) Min.Z = v.Z;

            if (v.X > Max.X) Max.X = v.X;
            if (v.Y > Max.Y) Max.Y = v.Y;
            if (v.Z > Max.Z) Max.Z = v.Z;
        }

        /// <summary>
        /// Grows another box to hold this one.
        /// </summary>
        public readonly void BuildBoundingBox(ref BBox bbox)
        {
            if (Min.X < bbox.Min.X) bbox.Min.X = Min.X;
            if (Min.Y < bbox.Min.Y) bbox.Min.Y = Min.Y;
            if (Min.Z < bbox.Min.Z) bbox.Min.Z = Min.Z;

            if (Max.X > bbox.Max.X) bbox.Max.X = Max.X;
            if (Max.Y > bbox.Max.Y) bbox.Max.Y = Max.Y;
            if (Max.Z > bbox.Max.Z) bbox.Max.Z = Max.Z;
        }

        public readonly bool Contains(Vector3 point)
        {
            return (point.X >= Min.X && point.X <= Max.X) &&
                   (point.Y >= Min.Y && point.Y <= Max.Y) &&
                   (point.Z >= Min.Z && point.Z <= Max.Z);
        }

        public void ConvertToGlobal(in WorldPosition pos)
        {
            var transform = Matrix4x4.CreateFromQuaternion(pos.Frame.Orientation) * Matrix4x4.CreateTranslation(pos.Frame.Origin);

            Min = Vector3.Transform(Min, transform);
            Max = Vector3.Transform(Max, transform);
        }

        /// <summary>
        /// Half the box's size on each axis. The client calls it the centre, and it is one only for a box that starts at the origin.
        /// </summary>
        public readonly Vector3 GetCenter()
        {
            return new Vector3((Max.X - Min.X) * 0.5f, (Max.Y - Min.Y) * 0.5f, (Max.Z - Min.Z) * 0.5f);
        }

        /// <summary>
        /// Writes the eight corners.
        /// </summary>
        /// <param name="corners">Room for <see cref="CornerCount"/>.</param>
        public readonly void GetCorners(Span<Vector3> corners)
        {
            corners[0] = new Vector3(Min.X, Min.Y, Min.Z);
            corners[1] = new Vector3(Min.X, Min.Y, Max.Z);
            corners[2] = new Vector3(Min.X, Max.Y, Min.Z);
            corners[3] = new Vector3(Min.X, Max.Y, Max.Z);
            corners[4] = new Vector3(Max.X, Min.Y, Min.Z);
            corners[5] = new Vector3(Max.X, Min.Y, Max.Z);
            corners[6] = new Vector3(Max.X, Max.Y, Min.Z);
            corners[7] = new Vector3(Max.X, Max.Y, Max.Z);
        }

        /// <summary>
        /// Makes the box hold nothing, so that <see cref="AdjustBBox"/> can grow it from the first point.
        /// </summary>
        public void InitForAdjustment()
        {
            Min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        }

        /// <summary>
        /// Becomes the box around another box, which is given against one position, in the landblock space of another position.
        /// </summary>
        public void LocalToGlobal(in BBox fromBox, in WorldPosition fromPos, in WorldPosition toPos)
        {
            Min = toPos.LocalToGlobal(fromPos, fromBox.Min);
            Max = toPos.LocalToGlobal(fromPos, fromBox.Max);

            AdjustBBox(toPos.LocalToGlobal(fromPos, new Vector3(fromBox.Max.X, fromBox.Max.Y, fromBox.Min.Z)));
            AdjustBBox(toPos.LocalToGlobal(fromPos, new Vector3(fromBox.Max.X, fromBox.Min.Y, fromBox.Max.Z)));
            AdjustBBox(toPos.LocalToGlobal(fromPos, new Vector3(fromBox.Min.X, fromBox.Max.Y, fromBox.Max.Z)));
            AdjustBBox(toPos.LocalToGlobal(fromPos, new Vector3(fromBox.Min.X, fromBox.Max.Y, fromBox.Min.Z)));
            AdjustBBox(toPos.LocalToGlobal(fromPos, new Vector3(fromBox.Max.X, fromBox.Min.Y, fromBox.Min.Z)));
            AdjustBBox(toPos.LocalToGlobal(fromPos, new Vector3(fromBox.Min.X, fromBox.Min.Y, fromBox.Max.Z)));
        }

        /// <summary>
        /// Becomes the box around another box, which is given against one position, in the own space of another position.
        /// </summary>
        public void LocalToLocal(in BBox fromBox, in WorldPosition fromPos, in WorldPosition toPos)
        {
            Min = toPos.LocalToLocal(fromPos, fromBox.Min);
            Max = toPos.LocalToLocal(fromPos, fromBox.Max);

            AdjustBBox(toPos.LocalToLocal(fromPos, new Vector3(fromBox.Max.X, fromBox.Max.Y, fromBox.Min.Z)));
            AdjustBBox(toPos.LocalToLocal(fromPos, new Vector3(fromBox.Max.X, fromBox.Min.Y, fromBox.Max.Z)));
            AdjustBBox(toPos.LocalToLocal(fromPos, new Vector3(fromBox.Min.X, fromBox.Max.Y, fromBox.Max.Z)));
            AdjustBBox(toPos.LocalToLocal(fromPos, new Vector3(fromBox.Min.X, fromBox.Max.Y, fromBox.Min.Z)));
            AdjustBBox(toPos.LocalToLocal(fromPos, new Vector3(fromBox.Max.X, fromBox.Min.Y, fromBox.Min.Z)));
            AdjustBBox(toPos.LocalToLocal(fromPos, new Vector3(fromBox.Min.X, fromBox.Min.Y, fromBox.Max.Z)));
        }
    }
}
