using System;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;

using OldFrame = global::ACE.Server.Physics.Animation.AFrame;
using OldPosition = global::ACE.Server.Physics.Common.Position;
using Plane = System.Numerics.Plane;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Asserts for the tests that run the same input through ACE.Server's physics and through the ACE.Physics library.
    /// Floats are compared by their bits, so that NaN equals NaN and +0 differs from -0: the library has to give the same floats, not close ones.
    /// </summary>
    internal static class SameBits
    {
        public static void Assert(float expected, float actual, string what)
        {
            if (BitConverter.SingleToInt32Bits(expected) != BitConverter.SingleToInt32Bits(actual))
                throw new AssertFailedException($"{what}: the server's physics gives {expected:R} (0x{BitConverter.SingleToInt32Bits(expected):X8}), the library {actual:R} (0x{BitConverter.SingleToInt32Bits(actual):X8})");
        }

        public static void Assert(double expected, double actual, string what)
        {
            if (BitConverter.DoubleToInt64Bits(expected) != BitConverter.DoubleToInt64Bits(actual))
                throw new AssertFailedException($"{what}: the server's physics gives {expected:R}, the library {actual:R}");
        }

        public static void Assert(Vector3 expected, Vector3 actual, string what)
        {
            Assert(expected.X, actual.X, what + ".X");
            Assert(expected.Y, actual.Y, what + ".Y");
            Assert(expected.Z, actual.Z, what + ".Z");
        }

        public static void Assert(Quaternion expected, Quaternion actual, string what)
        {
            Assert(expected.X, actual.X, what + ".X");
            Assert(expected.Y, actual.Y, what + ".Y");
            Assert(expected.Z, actual.Z, what + ".Z");
            Assert(expected.W, actual.W, what + ".W");
        }

        public static void Assert(Plane expected, Plane actual, string what)
        {
            Assert(expected.Normal, actual.Normal, what + ".Normal");
            Assert(expected.D, actual.D, what + ".D");
        }

        public static void Assert(OldFrame expected, WorldFrame actual, string what)
        {
            Assert(expected.Origin, actual.Origin, what + ".Origin");
            Assert(expected.Orientation, actual.Orientation, what + ".Orientation");
        }

        public static void Assert(OldPosition expected, WorldPosition actual, string what)
        {
            if (expected.ObjCellID != actual.Cell)
                throw new AssertFailedException($"{what}: the server's physics gives cell {expected.ObjCellID:X8}, the library {actual.Cell:X8}");

            Assert(expected.Frame, actual.Frame, what + ".Frame");
        }

        public static void Assert<T>(T expected, T actual, string what) where T : IEquatable<T>
        {
            if (!expected.Equals(actual))
                throw new AssertFailedException($"{what}: the server's physics gives {expected}, the library {actual}");
        }
    }
}
