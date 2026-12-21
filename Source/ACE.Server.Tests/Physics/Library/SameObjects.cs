using System.Collections.Generic;
using System.Linq;

using ACE.Physics.Common;

using OldObjCell = global::ACE.Server.Physics.Common.ObjCell;
using OldPhysicsObj = global::ACE.Server.Physics.PhysicsObj;
using OldPolygon = global::ACE.Server.Physics.Polygon;
using ObjCell = global::ACE.Physics.Common.ObjCell;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using Polygon = global::ACE.Physics.Common.Polygon;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Asserts that an object, a cell or a polygon of the library is in the state that its counterpart of ACE.Server's physics is in.
    /// </summary>
    internal static class SameObjects
    {
        public static void Assert(OldPolygon expected, Polygon actual, string what)
        {
            SameBits.Assert(expected != null, actual != null, what + " is there");

            if (expected == null)
                return;

            SameBits.Assert(expected.NumPoints, actual.NumPoints, what + " points");
            SameBits.Assert((int)expected.SidesType, (int)actual.SidesType, what + " sides");
            SameBits.Assert(expected.Plane, actual.Plane, what + " plane");

            for (var i = 0; i < actual.Vertices.Length; i++)
                SameBits.Assert(expected.Vertices[i].Origin, actual.Vertices[i], what + " vertex " + i);
        }

        /// <summary>
        /// The same object: what it is made of, where it and its parts are, the cells it is in and reaches into, how it stands and moves.
        /// </summary>
        public static void Assert(OldPhysicsObj expected, PhysicsObj actual, string what)
        {
            SameBits.Assert(expected != null, actual != null, what + " is there");

            if (expected == null)
                return;

            what += $" ({Worlds.Describe(expected)})";

            SameBits.Assert(expected.ID, actual.Id, what + " id");
            SameBits.Assert(expected.Position, actual.Position, what + " position");
            SameBits.Assert((uint)expected.State, (uint)actual.State, what + " state");
            SameBits.Assert((uint)expected.TransientState, (uint)actual.TransientState, what + " transient state");
            SameBits.Assert(expected.Scale, actual.Scale, what + " scale");
            SameBits.Assert(expected.DatObject, actual.DatObject, what + " is a dat object");
            SameBits.Assert(expected.Order, actual.Order, what + " order");
            SameBits.Assert(expected.CurCell == null ? 0 : expected.CurCell.ID, actual.CurCell == null ? 0 : actual.CurCell.Id, what + " cell");
            SameBits.Assert(expected.Velocity, actual.Velocity, what + " velocity");
            SameBits.Assert(expected.CachedVelocity, actual.CachedVelocity, what + " cached velocity");
            SameBits.Assert(expected.Acceleration, actual.Acceleration, what + " acceleration");
            SameBits.Assert(expected.Omega, actual.Omega, what + " omega");
            SameBits.Assert(expected.ContactPlane, actual.ContactPlane, what + " contact plane");
            SameBits.Assert(expected.ContactPlaneCellID, actual.ContactPlaneCellId, what + " contact plane cell");
            SameBits.Assert(expected.SlidingNormal, actual.SlidingNormal, what + " sliding normal");
            SameBits.Assert(expected.CollidingWithEnvironment, actual.CollidingWithEnvironment, what + " colliding with environment");

            SameBits.Assert(expected.PartArray != null, actual.PartArray != null, what + " has parts");

            if (expected.PartArray != null)
            {
                SameBits.Assert(expected.PartArray.GetDataID(), actual.PartArray.GetDataId(), what + " data id");
                SameBits.Assert(expected.PartArray.NumParts, actual.PartArray.NumParts, what + " parts");
                SameBits.Assert(expected.PartArray.Scale, actual.PartArray.Scale, what + " part array scale");

                for (var i = 0; i < expected.PartArray.NumParts; i++)
                {
                    var expectedPart = expected.PartArray.Parts[i];
                    var actualPart = actual.PartArray.Parts[i];

                    SameBits.Assert(expectedPart.GfxObj.ID, actualPart.GfxObj.Id, $"{what} part {i} model");
                    SameBits.Assert(expectedPart.GfxObjScale, actualPart.GfxObjScale, $"{what} part {i} scale");
                    SameBits.Assert(expectedPart.Pos, actualPart.Pos, $"{what} part {i} position");
                }
            }

            var expectedShadows = string.Join(" ", expected.ShadowObjects.Keys.Select(k => k.ToString("X8")));
            var actualShadows = string.Join(" ", actual.ShadowObjects.Select(s => s.Cell.Id.ToString("X8")));

            SameBits.Assert(expectedShadows, actualShadows, what + " cells it reaches into");

            var expectedCollisions = expected.CollisionTable == null ? "" :
                string.Join(" ", expected.CollisionTable.OrderBy(c => c.Key).Select(c => $"{c.Key:X8}{(c.Value.Ethereal ? "e" : "s")}{c.Value.TouchedTime:R}"));
            var actualCollisions = actual.CollisionTable == null ? "" :
                string.Join(" ", actual.CollisionTable.OrderBy(c => c.Key).Select(c => $"{c.Key:X8}{(c.Value.Ethereal ? "e" : "s")}{c.Value.TouchedTime:R}"));

            SameBits.Assert(expectedCollisions, actualCollisions, what + " objects it touches");
        }

        public static void Assert(IReadOnlyList<OldPhysicsObj> expected, IReadOnlyList<PhysicsObj> actual, string what)
        {
            SameBits.Assert(expected == null ? 0 : expected.Count, actual == null ? 0 : actual.Count, what + " count");

            if (expected == null)
                return;

            for (var i = 0; i < expected.Count; i++)
                Assert(expected[i], actual[i], $"{what} {i}");
        }

        /// <summary>
        /// The same objects in a cell, and the same objects reaching into it, in the same order.
        /// </summary>
        public static void AssertContents(OldObjCell expected, ObjCell actual, string what)
        {
            var expectedObjects = string.Join(" | ", expected.ObjectList.Select(Worlds.Describe));
            var actualObjects = string.Join(" | ", actual.ObjectList.Select(Worlds.Describe));

            SameBits.Assert(expectedObjects, actualObjects, what + " objects");

            var expectedShadows = string.Join(" | ", expected.ShadowObjectList.Select(s => Worlds.Describe(s.PhysicsObj)));
            var actualShadows = string.Join(" | ", actual.ShadowObjectList.Select(s => Worlds.Describe(s.PhysicsObj)));

            SameBits.Assert(expectedShadows, actualShadows, what + " objects reaching in");
        }
    }
}
