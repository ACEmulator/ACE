using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader;
using ACE.Physics.Common;

using OldBBox = global::ACE.Server.Physics.Collision.BBox;
using OldBspNode = global::ACE.Server.Physics.BSP.BSPNode;
using OldBspLeaf = global::ACE.Server.Physics.BSP.BSPLeaf;
using OldBspTree = global::ACE.Server.Physics.BSP.BSPTree;
using OldCellStruct = global::ACE.Server.Physics.Common.CellStruct;
using OldGfxObj = global::ACE.Server.Physics.Collision.GfxObj;
using OldPolygon = global::ACE.Server.Physics.Polygon;
using OldRay = global::ACE.Server.Physics.Ray;
using OldSphere = global::ACE.Server.Physics.Sphere;
using OldSpherePath = global::ACE.Server.Physics.Animation.SpherePath;
using BBox = global::ACE.Physics.Common.BBox;
using Polygon = global::ACE.Physics.Common.Polygon;
using Ray = global::ACE.Physics.Common.Ray;
using Sphere = global::ACE.Physics.Common.Sphere;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library's models and cell structures against those of ACE.Server's physics, for every one in the portal dat:
    /// the same trees and polygons, and the same answers to the same questions.
    /// </summary>
    [TestClass]
    public class StaticGeometryTests
    {
        private const int QueriesPerTree = 40;

        [TestMethod]
        public void EveryModel_IsBuiltAndAnswersAsTheServers()
        {
            var data = DatFiles.Require();
            var inputs = new Inputs(21);

            var models = 0;
            var solid = 0;
            var adjustedToPlane = 0;
            var unbuildable = new List<uint>();

            foreach (var id in data.PortalDat.AllFiles.Keys.Where(k => k >> 24 == 0x01).OrderBy(k => k))
            {
                var dat = data.PortalDat.ReadFromDat<DatLoader.FileTypes.GfxObj>(id);

                var actual = data.GetGfxObj(id);
                var what = $"model {id:X8}";

                OldGfxObj expected;

                try
                {
                    expected = new OldGfxObj(dat);
                }
                catch (KeyNotFoundException)
                {
                    // The server builds the tree of the polygons that are drawn, and this model's tree names a polygon that the model
                    // does not have. The library does not build that tree, so it has the model where the server has an exception.
                    unbuildable.Add(id);
                    continue;
                }

                SameBits.Assert(expected.ID, actual.Id, what + " id");
                AssertSame(expected.PhysicsSphere, actual.PhysicsSphere, what + " physics sphere");
                AssertSame(expected.DrawingSphere, actual.DrawingSphere, what + " drawing sphere");
                SameBits.Assert(expected.GfxBoundBox.Min, actual.GfxBoundBox.Min, what + " box min");
                SameBits.Assert(expected.GfxBoundBox.Max, actual.GfxBoundBox.Max, what + " box max");

                SameBits.Assert(expected.PhysicsBSP != null, actual.PhysicsBsp != null, what + " has a physics tree");

                models++;

                if (expected.PhysicsBSP == null)
                    continue;

                solid++;

                AssertSame(expected.PhysicsBSP.RootNode, actual.PhysicsBsp.RootNode, true, what);
                AssertSameAnswers(expected.PhysicsBSP, actual.PhysicsBsp, actual.PhysicsBsp.GetSphere(), inputs, what, ref adjustedToPlane);
            }

            Console.WriteLine($"{models} models, {solid} with a physics tree");
            Console.WriteLine($"{unbuildable.Count} models that the server's physics cannot build: {string.Join(" ", unbuildable.Select(id => id.ToString("X8")))}");

            Console.WriteLine($"{adjustedToPlane} spheres taken back to where they touch");

            Assert.IsGreaterThan(1000, solid);
            Assert.IsGreaterThan(100, adjustedToPlane);
        }

        [TestMethod]
        public void EveryCellStructure_IsBuiltAndAnswersAsTheServers()
        {
            var data = DatFiles.Require();
            var inputs = new Inputs(22);

            var structures = 0;
            var adjustedToPlane = 0;
            Span<Vector3> corners = stackalloc Vector3[BBox.CornerCount];

            foreach (var id in data.PortalDat.AllFiles.Keys.Where(k => k >> 24 == 0x0D).OrderBy(k => k))
            {
                var environment = data.PortalDat.ReadFromDat<DatLoader.FileTypes.Environment>(id);

                foreach (var kvp in environment.Cells.OrderBy(c => c.Key))
                {
                    var expected = new OldCellStruct(kvp.Value);
                    var actual = data.GetCellStruct(id, kvp.Key);
                    var what = $"environment {id:X8} structure {kvp.Key}";

                    structures++;

                    SameBits.Assert(expected.Portals.Count, actual.Portals.Length, what + " portals");

                    for (var i = 0; i < actual.Portals.Length; i++)
                        AssertSame(expected.Portals[i], actual.Portals[i], what + " portal " + i);

                    foreach (var polygon in expected.Polygons)
                        AssertSame(polygon.Value, actual.GetPolygon(polygon.Key), what + " polygon " + polygon.Key);

                    SameBits.Assert(expected.PhysicsBSP != null, actual.PhysicsBsp != null, what + " has a physics tree");
                    SameBits.Assert(expected.CellBSP != null, actual.CellBsp != null, what + " has a cell tree");

                    AssertSame(expected.PhysicsBSP.RootNode, actual.PhysicsBsp.RootNode, true, what + " physics tree");
                    AssertSame(expected.CellBSP.RootNode, actual.CellBsp.RootNode, false, what + " cell tree");

                    var around = actual.PhysicsBsp.GetSphere();

                    AssertSameAnswers(expected.PhysicsBSP, actual.PhysicsBsp, around, inputs, what, ref adjustedToPlane);

                    for (var q = 0; q < QueriesPerTree; q++)
                    {
                        var point = Near(around, inputs);
                        var radius = inputs.Float(0.05f, 2f);

                        SameBits.Assert(expected.point_in_cell(point), actual.PointInCell(point), what + " PointInCell");
                        SameBits.Assert((int)expected.sphere_intersects_cell(point, radius), (int)actual.SphereIntersectsCell(point, radius), what + " SphereIntersectsCell");
                        SameBits.Assert((int)expected.sphere_intersects_cell(new OldSphere(point, radius)), (int)actual.SphereIntersectsCell(new Sphere(point, radius)), what + " SphereIntersectsCell of a sphere");

                        var size = inputs.Vector(0, 3);
                        var box = new BBox(point, point + size);
                        var oldBox = new OldBBox { Min = box.Min, Max = box.Max };

                        SameBits.Assert(expected.box_intersects_cell(oldBox), actual.BoxIntersectsCell(box), what + " BoxIntersectsCell");
                    }
                }
            }

            Console.WriteLine($"{structures} cell structures");
            Console.WriteLine($"{adjustedToPlane} spheres taken back to where they touch");

            Assert.IsGreaterThan(3000, structures);
            Assert.IsGreaterThan(100, adjustedToPlane);
        }

        /// <summary>
        /// A point in or around a sphere: most of the questions should meet the geometry.
        /// </summary>
        private static Vector3 Near(in Sphere around, Inputs inputs)
        {
            var reach = Math.Max(around.Radius, 0.5f) * 1.2f;

            return around.Center + inputs.PlainVector(-reach, reach);
        }

        /// <param name="adjustedToPlane">Counts the spheres that AdjustToPlane found a place for.</param>
        private static void AssertSameAnswers(OldBspTree expected, BspTree actual, Sphere around, Inputs inputs, string what, ref int adjustedToPlane)
        {
            for (var q = 0; q < QueriesPerTree; q++)
            {
                var center = Near(around, inputs);
                var radius = inputs.Chance(4) ? inputs.Float(0.01f, 0.2f) : inputs.Plain(0.1f, 1.5f);
                var movement = inputs.Chance(8) ? inputs.Vector(-0.001f, 0.001f) : inputs.PlainVector(-1.5f, 1.5f);
                var up = inputs.Chance(3) ? Vector3.UnitZ : inputs.UnitVector();

                var sphere = new Sphere(center, radius);
                var oldSphere = new OldSphere(center, radius);

                SameBits.Assert(expected.RootNode.point_intersects_solid(center), actual.RootNode.PointIntersectsSolid(center), what + " PointIntersectsSolid");

                // a moving sphere against the polygons
                OldPolygon oldHit = null;
                Polygon hit = null;
                var oldContact = Vector3.Zero;
                var contact = Vector3.Zero;

                SameBits.Assert(
                    expected.RootNode.sphere_intersects_poly(oldSphere, movement, ref oldHit, ref oldContact),
                    actual.RootNode.SphereIntersectsPoly(sphere, movement, ref hit, ref contact), what + " SphereIntersectsPoly");
                SameBits.Assert(oldContact, contact, what + " SphereIntersectsPoly's contact point");
                AssertSame(oldHit, hit, what + " SphereIntersectsPoly's polygon");

                if (hit != null)
                {
                    AssertSamePolygonAnswers(oldHit, hit, sphere, movement, up, inputs, what);

                    // back along the movement to where the sphere just touches
                    var start = center - movement;
                    var adjusted = sphere;
                    var oldAdjusted = new OldSphere(center, radius);

                    // The server's physics never answers yes. Its first loop tries only a movement that starts at the polygon's plane, which
                    // is where retail's leaves the loop, and its second loop gives up where retail's ends the search. The library has
                    // retail's loops: the sphere ends at the start of the movement, or at a place that was tried and is clear of the tree.
                    var oldFound = expected.adjust_to_plane(oldAdjusted, start, oldHit, oldContact);
                    var found = actual.AdjustToPlane(ref adjusted, start, hit, contact);

                    Assert.IsFalse(oldFound, what + " adjust_to_plane of the server's physics");

                    if (found && adjusted.Center != start)
                    {
                        var touched = hit;
                        var touchedAt = contact;

                        Assert.IsFalse(actual.RootNode.SphereIntersectsPoly(adjusted, center - start, ref touched, ref touchedAt), what + " AdjustToPlane's place is clear");

                        adjustedToPlane++;
                    }
                }

                // a sphere being placed
                foreach (var centerCheck in new[] { false, true })
                {
                    SameBits.Assert(
                        expected.RootNode.sphere_intersects_solid(oldSphere, centerCheck),
                        actual.RootNode.SphereIntersectsSolid(sphere, centerCheck), what + " SphereIntersectsSolid");

                    OldPolygon oldSolidHit = null;
                    Polygon solidHit = null;
                    var oldCenterSolid = false;
                    var centerSolid = false;
                    var reach = radius * (1 + inputs.Int(3));

                    SameBits.Assert(
                        expected.RootNode.sphere_intersects_solid_poly(oldSphere, reach, ref oldCenterSolid, ref oldSolidHit, centerCheck),
                        actual.RootNode.SphereIntersectsSolidPoly(sphere, reach, ref centerSolid, ref solidHit, centerCheck), what + " SphereIntersectsSolidPoly");
                    SameBits.Assert(oldCenterSolid, centerSolid, what + " SphereIntersectsSolidPoly's solid centre");
                    AssertSame(oldSolidHit, solidHit, what + " SphereIntersectsSolidPoly's polygon");

                    if (solidHit != null)
                    {
                        var placed = sphere;
                        var other = new Sphere(center + up, radius);
                        var oldPlaced = new OldSphere(center, radius);
                        var oldOther = new OldSphere(center + up, radius);
                        var hasOther = inputs.Chance(2);

                        solidHit.AdjustToPlacementPoly(ref placed, ref other, hasOther, reach, centerSolid, centerCheck);
                        oldSolidHit.adjust_to_placement_poly(oldPlaced, hasOther ? oldOther : null, reach, oldCenterSolid, centerCheck);

                        SameBits.Assert(oldPlaced.Center, placed.Center, what + " AdjustToPlacementPoly");
                        SameBits.Assert(oldOther.Center, other.Center, what + " AdjustToPlacementPoly's other sphere");
                    }
                }

                // a sphere that steps down onto what can be walked on
                var allowance = inputs.Chance(2) ? PhysicsGlobals.FloorZ : PhysicsGlobals.LandingZ;
                var walkInterp = inputs.Chance(2) ? 1.0f : inputs.Float(0, 1);

                var oldPath = new OldSpherePath { WalkableAllowance = allowance, WalkInterp = walkInterp };

                SameBits.Assert(
                    expected.RootNode.hits_walkable(oldPath, oldSphere, up),
                    actual.RootNode.HitsWalkable(allowance, sphere, up), what + " HitsWalkable");

                OldPolygon oldWalkable = null;
                Polygon walkable = null;
                var oldChanged = false;
                var changed = false;
                var stepped = sphere;
                var oldStepped = new OldSphere(center, radius);
                var interp = walkInterp;
                var step = inputs.Chance(2) ? up * -inputs.Plain(0.05f, 1.5f) : movement;

                expected.RootNode.find_walkable(oldPath, oldStepped, ref oldWalkable, step, up, ref oldChanged);
                actual.RootNode.FindWalkable(ref interp, allowance, ref stepped, ref walkable, step, up, ref changed);

                SameBits.Assert(oldChanged, changed, what + " FindWalkable");
                SameBits.Assert(oldStepped.Center, stepped.Center, what + " FindWalkable's sphere");
                SameBits.Assert(oldPath.WalkInterp, interp, what + " FindWalkable's part of the step");
                AssertSame(oldWalkable, walkable, what + " FindWalkable's polygon");
            }
        }

        private static void AssertSamePolygonAnswers(OldPolygon expected, Polygon actual, Sphere sphere, Vector3 movement, Vector3 up, Inputs inputs, string what)
        {
            var oldSphere = new OldSphere(sphere.Center, sphere.Radius);

            SameBits.Assert(expected.check_walkable(oldSphere, up), actual.CheckWalkable(sphere, up), what + " CheckWalkable");
            SameBits.Assert(expected.check_small_walkable(oldSphere, up), actual.CheckSmallWalkable(sphere, up), what + " CheckSmallWalkable");
            SameBits.Assert(expected.hits_sphere(oldSphere), actual.HitsSphere(sphere), what + " HitsSphere");
            SameBits.Assert(expected.point_in_polygon(sphere.Center), actual.PointInPolygon(sphere.Center), what + " PointInPolygon");

            foreach (var side in new[] { ACE.Entity.Enum.Sidedness.Positive, ACE.Entity.Enum.Sidedness.Negative })
                SameBits.Assert(expected.point_in_poly2D(sphere.Center, side), actual.PointInPoly2D(sphere.Center, side), what + " PointInPoly2D");

            var oldNormal = Vector3.Zero;
            var normal = Vector3.Zero;
            SameBits.Assert(expected.find_crossed_edge(oldSphere, up, ref oldNormal), actual.FindCrossedEdge(sphere, up, ref normal), what + " FindCrossedEdge");
            SameBits.Assert(oldNormal, normal, what + " FindCrossedEdge's normal");

            var oldContact = Vector3.Zero;
            var contact = Vector3.Zero;
            SameBits.Assert(expected.polygon_hits_sphere(oldSphere, ref oldContact), actual.PolygonHitsSphere(sphere, ref contact), what + " PolygonHitsSphere");
            SameBits.Assert(oldContact, contact, what + " PolygonHitsSphere's contact point");

            // The radius is taken from behind the plane for a movement that starts behind it. The server's physics does that for a short
            // movement instead. Where the two differ, the library's answer is the server's for a sphere with its radius turned around.
            var touchStart = sphere.Center - movement;
            var startToPlane = Vector3.Dot(touchStart, expected.Plane.Normal) + expected.Plane.D;
            var sameRadius = Math.Abs(startToPlane) < sphere.Radius || (startToPlane <= 0.0f) == (movement.LengthSquared() <= sphere.Radius * sphere.Radius);

            SameBits.Assert(
                expected.adjust_sphere_to_poly(sameRadius ? oldSphere : new OldSphere(sphere.Center, -sphere.Radius), touchStart, movement),
                actual.AdjustSphereToPoly(sphere, touchStart, movement), what + " AdjustSphereToPoly");

            var direction = movement.LengthSquared() < 1e-6f ? Vector3.UnitZ : Vector3.Normalize(movement);
            var ray = new Ray(sphere.Center - direction * 2, direction, 4);
            var oldRay = new OldRay(sphere.Center - direction * 2, direction, 4);
            var oldTime = -1f;
            var time = -1f;
            SameBits.Assert(expected.polygon_hits_ray(oldRay, ref oldTime), actual.PolygonHitsRay(ray, ref time), what + " PolygonHitsRay");
            SameBits.Assert(oldTime, time, what + " PolygonHitsRay's time");

            var allowance = inputs.Chance(2) ? PhysicsGlobals.FloorZ : PhysicsGlobals.LandingZ;
            var oldPath = new OldSpherePath { WalkableAllowance = allowance, WalkInterp = 1.0f };
            SameBits.Assert(expected.walkable_hits_sphere(oldPath, oldSphere, up), actual.WalkableHitsSphere(allowance, sphere, up), what + " WalkableHitsSphere");

            var interp = 1.0f;
            var moved = sphere;
            var oldMoved = new OldSphere(sphere.Center, sphere.Radius);
            SameBits.Assert(expected.adjust_sphere_to_plane(oldPath, oldMoved, movement), actual.AdjustSphereToPlane(ref interp, ref moved, movement), what + " AdjustSphereToPlane");
            SameBits.Assert(oldMoved.Center, moved.Center, what + " AdjustSphereToPlane's sphere");
            SameBits.Assert(oldPath.WalkInterp, interp, what + " AdjustSphereToPlane's part of the step");
        }

        private static void AssertSame(OldBspNode expected, BspNode actual, bool physicsTree, string what)
        {
            SameBits.Assert(expected is OldBspLeaf, actual.IsLeaf, what + " leaf");
            AssertSame(expected.SplittingPlane, actual.SplittingPlane, what + " plane");

            if (physicsTree)
                AssertSame(expected.Sphere, actual.Sphere, what + " sphere");

            if (expected is OldBspLeaf leaf)
            {
                SameBits.Assert(leaf.LeafIdx, actual.LeafIndex, what + " leaf index");
                SameBits.Assert(leaf.Solid, actual.Solid, what + " solid");
            }

            SameBits.Assert(expected.NumPolys, actual.Polygons.Length, what + " polygons");

            for (var i = 0; i < actual.Polygons.Length; i++)
                AssertSame(expected.Polygons[i], actual.Polygons[i], what + " polygon " + i);

            SameBits.Assert(expected.PosNode != null, actual.PosNode != null, what + " has a positive side");
            SameBits.Assert(expected.NegNode != null, actual.NegNode != null, what + " has a negative side");

            if (expected.PosNode != null)
                AssertSame(expected.PosNode, actual.PosNode, physicsTree, what + "+");

            if (expected.NegNode != null)
                AssertSame(expected.NegNode, actual.NegNode, physicsTree, what + "-");
        }

        private static void AssertSame(OldPolygon expected, Polygon actual, string what)
        {
            SameBits.Assert(expected != null, actual != null, what + " is there");

            if (expected == null)
                return;

            SameBits.Assert(expected.NumPoints, actual.NumPoints, what + " points");
            SameBits.Assert((int)expected.SidesType, (int)actual.SidesType, what + " sides");
            AssertSame(expected.Plane, actual.Plane, what + " plane");

            for (var i = 0; i < actual.Vertices.Length; i++)
                SameBits.Assert(expected.Vertices[i].Origin, actual.Vertices[i], what + " vertex " + i);
        }

        private static void AssertSame(System.Numerics.Plane expected, System.Numerics.Plane actual, string what)
        {
            SameBits.Assert(expected.Normal, actual.Normal, what + " normal");
            SameBits.Assert(expected.D, actual.D, what + " distance");
        }

        private static void AssertSame(OldSphere expected, Sphere actual, string what)
        {
            SameBits.Assert(expected.Center, actual.Center, what + " centre");
            SameBits.Assert(expected.Radius, actual.Radius, what + " radius");
        }

        private static void AssertSame(OldSphere expected, Sphere? actual, string what)
        {
            SameBits.Assert(expected != null, actual.HasValue, what + " is there");

            if (expected != null)
                AssertSame(expected, actual.Value, what);
        }
    }
}
