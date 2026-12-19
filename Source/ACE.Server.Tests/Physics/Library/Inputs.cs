using System;
using System.Numerics;

using ACE.Entity;

using OldFrame = global::ACE.Server.Physics.Animation.AFrame;
using OldPosition = global::ACE.Server.Physics.Common.Position;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The same made-up inputs on every run, in the form each side takes them. A share of them are the awkward ones:
    /// zero, values at the tolerance, NaN, and orientations that are not of unit length.
    /// </summary>
    internal sealed class Inputs
    {
        private static readonly float[] Awkward = { 0f, -0f, 0.0002f, -0.0002f, 0.00019f, 0.00021f, 1f, -1f, 24f, 192f, 1e-8f, 1e8f, float.NaN };

        private readonly Random random;

        public Inputs(int seed)
        {
            random = new Random(seed);
        }

        public int Int(int max)
        {
            return random.Next(max);
        }

        public bool Chance(int oneIn)
        {
            return random.Next(oneIn) == 0;
        }

        public float Float(float min, float max)
        {
            if (Chance(25))
                return Awkward[random.Next(Awkward.Length)];

            return min + (float)random.NextDouble() * (max - min);
        }

        /// <summary>
        /// Never one of the awkward values.
        /// </summary>
        public float Plain(float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        public Vector3 Vector(float min, float max)
        {
            return new Vector3(Float(min, max), Float(min, max), Float(min, max));
        }

        public Vector3 PlainVector(float min, float max)
        {
            return new Vector3(Plain(min, max), Plain(min, max), Plain(min, max));
        }

        public Vector3 UnitVector()
        {
            var v = PlainVector(-1, 1);

            return v.LengthSquared() < 0.01f ? Vector3.UnitZ : Vector3.Normalize(v);
        }

        public Quaternion Orientation()
        {
            if (Chance(20))
                return Quaternion.Identity;

            var q = new Quaternion(Plain(-1, 1), Plain(-1, 1), Plain(-1, 1), Plain(-1, 1));

            if (Chance(20))
                return q;

            if (Chance(50))
                return new Quaternion(Float(-1, 1), Float(-1, 1), Float(-1, 1), Float(-1, 1));

            return q.LengthSquared() < 0.01f ? Quaternion.Identity : Quaternion.Normalize(q);
        }

        /// <summary>
        /// An orientation that only turns about the up axis, as most things in the world have.
        /// </summary>
        public Quaternion Upright()
        {
            return Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Plain(-MathF.PI, MathF.PI));
        }

        public WorldFrame Frame()
        {
            return new WorldFrame(Vector(-50, 250), Chance(2) ? Upright() : Orientation());
        }

        /// <summary>
        /// A cell of a landblock on the map: outdoors as a rule, sometimes indoors. Columns and rows stop at 254, the map's last.
        /// </summary>
        public uint Cell()
        {
            var block = (uint)random.Next(255) << 24 | (uint)random.Next(255) << 16;
            var cell = Chance(4) ? (uint)(0x100 + random.Next(0x300)) : (uint)(1 + random.Next(64));

            return block | cell;
        }

        /// <summary>
        /// A cell in the same landblock as another, or in one next to it, or anywhere.
        /// </summary>
        public uint CellNear(uint cell)
        {
            switch (random.Next(4))
            {
                case 0:
                    return (cell & 0xFFFF0000) | (uint)(1 + random.Next(64));
                case 1:
                case 2:
                    var x = Math.Clamp((int)(cell >> 24) + random.Next(3) - 1, 0, 254);
                    var y = Math.Clamp((int)((cell >> 16) & 0xFF) + random.Next(3) - 1, 0, 254);
                    return (uint)x << 24 | (uint)y << 16 | (uint)(1 + random.Next(64));
                default:
                    return Cell();
            }
        }

        public WorldPosition Position()
        {
            return new WorldPosition(Cell(), Frame());
        }

        public WorldPosition PositionNear(in WorldPosition position)
        {
            return new WorldPosition(CellNear(position.Cell), Frame());
        }

        public static OldFrame Old(in WorldFrame frame)
        {
            return new OldFrame(frame.Origin, frame.Orientation);
        }

        public static OldPosition Old(in WorldPosition position)
        {
            return new OldPosition(position.Cell, Old(position.Frame));
        }
    }
}
