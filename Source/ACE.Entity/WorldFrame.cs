using System;
using System.Numerics;

namespace ACE.Entity
{
    /// <summary>
    /// An origin and an orientation: where something is and how it is turned, in a cell, on an object or against another frame.<para />
    /// The arithmetic is the game client's, and every result is kept bit for bit, because physics has to put an object where the client puts it.
    /// So a method here is not to be simplified without a test that compares the floats.<para />
    /// <c>default</c> is not a frame that can be used: its orientation is all zero. Start from <see cref="Identity"/>.
    /// </summary>
    public struct WorldFrame : IEquatable<WorldFrame>
    {
        private const float Epsilon = 0.0002f;

        public Vector3 Origin;
        public Quaternion Orientation;

        public WorldFrame(Vector3 origin, Quaternion orientation)
        {
            Origin = origin;
            Orientation = orientation;
        }

        /// <summary>
        /// At the origin and not turned.
        /// </summary>
        public static WorldFrame Identity => new WorldFrame(Vector3.Zero, Quaternion.Identity);

        /// <summary>
        /// The frame <paramref name="b"/>, which is given against <paramref name="a"/>, in the space that <paramref name="a"/> is given in.
        /// </summary>
        public static WorldFrame Combine(in WorldFrame a, in WorldFrame b)
        {
            return new WorldFrame(a.Origin + Vector3.Transform(b.Origin, a.Orientation), Quaternion.Multiply(a.Orientation, b.Orientation));
        }

        /// <summary>
        /// As <see cref="Combine(in WorldFrame, in WorldFrame)"/>, with the origin of <paramref name="b"/> scaled first.
        /// </summary>
        public static WorldFrame Combine(in WorldFrame a, in WorldFrame b, Vector3 scale)
        {
            return new WorldFrame(a.Origin + Vector3.Transform(b.Origin * scale, a.Orientation), Quaternion.Multiply(a.Orientation, b.Orientation));
        }

        public readonly Vector3 GlobalToLocal(Vector3 point)
        {
            return GlobalToLocalVec(point - Origin);
        }

        /// <summary>
        /// Turns a direction into this frame's space. The origin plays no part.
        /// </summary>
        public readonly Vector3 GlobalToLocalVec(Vector3 vector)
        {
            var rotate = Matrix4x4.Transpose(Matrix4x4.CreateFromQuaternion(Orientation));
            return Vector3.Transform(vector, rotate);
        }

        public readonly Vector3 LocalToGlobal(Vector3 point)
        {
            return Origin + LocalToGlobalVec(point);
        }

        /// <summary>
        /// Turns a direction out of this frame's space. The origin plays no part.
        /// </summary>
        public readonly Vector3 LocalToGlobalVec(Vector3 vector)
        {
            return Vector3.Transform(vector, Orientation);
        }

        /// <summary>
        /// No part is NaN, and the orientation is of unit length.
        /// </summary>
        public readonly bool IsValid()
        {
            return IsValidExceptForHeading() && IsValid(Orientation);
        }

        public readonly bool IsValidExceptForHeading()
        {
            return !float.IsNaN(Origin.X) && !float.IsNaN(Origin.Y) && !float.IsNaN(Origin.Z);
        }

        private static bool IsValid(Quaternion q)
        {
            if (float.IsNaN(q.X) || float.IsNaN(q.Y) || float.IsNaN(q.Z) || float.IsNaN(q.W))
                return false;

            var length = q.Length();

            if (float.IsNaN(length))
                return false;

            return Math.Abs(length - 1.0f) <= Epsilon * 5.0f;
        }

        /// <summary>
        /// The compass heading in degrees: 0 is north, 90 east.
        /// </summary>
        public readonly float GetHeading()
        {
            var matrix = Matrix4x4.CreateFromQuaternion(Orientation);
            var heading = (float)Math.Atan2(matrix.M22, matrix.M21);
            return (450.0f - ToDegrees(heading)) % 360.0f;
        }

        /// <summary>
        /// The direction that the frame faces, as a vector.
        /// </summary>
        public readonly Vector3 GetVectorHeading()
        {
            var matrix = Matrix4x4.CreateFromQuaternion(Orientation);
            return new Vector3(matrix.M21, matrix.M22, matrix.M23);
        }

        public void SetHeading(float degrees)
        {
            var rads = ToRadians(degrees);
            var matrix = Matrix4x4.CreateFromQuaternion(Orientation);
            SetVectorHeading(new Vector3((float)Math.Sin(rads), (float)Math.Cos(rads), matrix.M23 + matrix.M13));
        }

        /// <summary>
        /// Faces the frame along a direction. A direction too short to have one changes nothing.
        /// </summary>
        public void SetVectorHeading(Vector3 heading)
        {
            var normal = heading;
            var length = normal.Length();

            if (length < Epsilon)
                return;

            normal *= 1.0f / length;

            var zDeg = 450.0f - ToDegrees((float)Math.Atan2(normal.Y, normal.X));
            var zRot = -ToRadians(zDeg % 360.0f);
            var xRot = (float)Math.Asin(normal.Z);

            SetRotate(Quaternion.CreateFromYawPitchRoll(xRot, 0, zRot));
        }

        public void SetRotate(Quaternion orientation)
        {
            Orientation = Quaternion.Normalize(orientation);
        }

        /// <summary>
        /// Turns the frame by angles about its own axes.
        /// </summary>
        public void Rotate(Vector3 rotation)
        {
            GRotate(Vector3.Transform(rotation, Orientation));
        }

        /// <summary>
        /// Turns the frame by angles about the axes of the space it is in.
        /// </summary>
        public void GRotate(Vector3 rotation)
        {
            if (rotation != Vector3.Zero)
                Orientation *= Quaternion.CreateFromYawPitchRoll(rotation.X, rotation.Y, rotation.Z);

            Orientation = Quaternion.Normalize(Orientation);
        }

        public void Rotate(Quaternion rotation)
        {
            Orientation = Quaternion.Normalize(Quaternion.Multiply(rotation, Orientation));
        }

        public void Subtract(in WorldFrame frame)
        {
            Origin -= Vector3.Transform(frame.Origin, frame.Orientation);
            Orientation *= Quaternion.Inverse(frame.Orientation);
        }

        public void InterpolateOrigin(in WorldFrame from, in WorldFrame to, float t)
        {
            Origin = Vector3.Lerp(from.Origin, to.Origin, t);
        }

        public void InterpolateRotation(in WorldFrame from, in WorldFrame to, float t)
        {
            Orientation = Quaternion.Lerp(from.Orientation, to.Orientation, t);
        }

        /// <summary>
        /// The turn that three angles make, as an orientation of unit length.
        /// </summary>
        public static Quaternion GetRotateOffset(Vector3 offset)
        {
            return Quaternion.Normalize(Quaternion.CreateFromYawPitchRoll(offset.X, offset.Y, offset.Z));
        }

        private static float ToRadians(float degrees)
        {
            return (float)(Math.PI / 180.0f * degrees);
        }

        private static float ToDegrees(float radians)
        {
            return (float)(180.0f / Math.PI * radians);
        }

        /// <summary>
        /// Exactly the same floats. Physics compares within a tolerance, in its own code.
        /// </summary>
        public readonly bool Equals(WorldFrame other)
        {
            return Origin == other.Origin && Orientation == other.Orientation;
        }

        public override readonly bool Equals(object obj)
        {
            return obj is WorldFrame other && Equals(other);
        }

        public override readonly int GetHashCode()
        {
            return HashCode.Combine(Origin, Orientation);
        }

        public static bool operator ==(WorldFrame left, WorldFrame right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(WorldFrame left, WorldFrame right)
        {
            return !left.Equals(right);
        }

        public override readonly string ToString()
        {
            return $"[{Origin.X} {Origin.Y} {Origin.Z}] {Orientation.W} {Orientation.X} {Orientation.Y} {Orientation.Z}";
        }
    }
}
