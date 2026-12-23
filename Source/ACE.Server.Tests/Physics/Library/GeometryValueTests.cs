using System;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Physics.Common;

using BBox = global::ACE.Physics.Common.BBox;
using OldBBox = global::ACE.Server.Physics.Collision.BBox;
using OldPlaneExtensions = global::ACE.Server.Physics.Extensions.PlaneExtensions;
using OldRay = global::ACE.Server.Physics.Ray;
using OldScalarExtensions = global::ACE.Server.Physics.Extensions.FloatExtensions;
using OldSphere = global::ACE.Server.Physics.Sphere;
using OldVec = global::ACE.Server.Physics.Common.Vec;
using OldVectorExtensions = global::ACE.Server.Physics.Extensions.Vector3Extensions;
using Plane = System.Numerics.Plane;
using Ray = global::ACE.Physics.Common.Ray;
using Sphere = global::ACE.Physics.Common.Sphere;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library's small geometry values and helpers against those of ACE.Server's physics: the same input, the same floats.
    /// </summary>
    [TestClass]
    public class GeometryValueTests
    {
        private const int Rounds = 20000;

        [TestMethod]
        public void ScalarsAndVectors_ComeOutAsTheServers()
        {
            var inputs = new Inputs(11);

            for (var i = 0; i < Rounds; i++)
            {
                var f = inputs.Float(-720, 720);
                var min = inputs.Float(-10, 10);
                var max = inputs.Float(-10, 10);

                SameBits.Assert(OldScalarExtensions.ToRadians(f), f.ToRadians(), "ToRadians");
                SameBits.Assert(OldScalarExtensions.ToDegrees(f), f.ToDegrees(), "ToDegrees");
                SameBits.Assert(OldScalarExtensions.Clamp(f, min, max), f.Clamp(min, max), "Clamp");

                var a = inputs.Chance(4) ? inputs.Vector(-0.0005f, 0.0005f) : inputs.Vector(-50, 50);
                var b = inputs.Vector(-50, 50);

                SameBits.Assert(OldVectorExtensions.Dot2D(a, b), a.Dot2D(b), "Dot2D");
                SameBits.Assert(OldVectorExtensions.IsValid(a), a.IsValid(), "IsValid");
                SameBits.Assert(OldVectorExtensions.Length2D(a), a.Length2D(), "Length2D");
                SameBits.Assert(OldVectorExtensions.LengthSquared2D(a), a.LengthSquared2D(), "LengthSquared2D");
                SameBits.Assert(OldVec.IsZero(a), VectorExtensions.IsZero(a), "IsZero");

                var normal = a;
                var oldNormal = a;
                SameBits.Assert(OldVec.NormalizeCheckSmall(ref oldNormal), VectorExtensions.NormalizeCheckSmall(ref normal), "NormalizeCheckSmall's result");
                SameBits.Assert(oldNormal, normal, "NormalizeCheckSmall");
            }
        }

        [TestMethod]
        public void Planes_ComeOutAsTheServers()
        {
            var inputs = new Inputs(12);

            for (var i = 0; i < Rounds; i++)
            {
                var plane = MakePlane(inputs);
                var point = inputs.Vector(-50, 50);
                var bias = inputs.Chance(2) ? 0f : inputs.Float(-0.01f, 0.01f);

                SameBits.Assert((int)OldPlaneExtensions.GetSide(plane, point, bias), (int)plane.GetSide(point, bias), "GetSide");

                var snapped = point;
                var oldSnapped = point;
                plane.SnapToPlane(ref snapped);
                OldPlaneExtensions.SnapToPlane(plane, ref oldSnapped);
                SameBits.Assert(oldSnapped, snapped, "SnapToPlane");

                var raised = point;
                var oldRaised = point;
                SameBits.Assert(OldPlaneExtensions.set_height(plane, ref oldRaised), plane.SetHeight(ref raised), "SetHeight's result");
                SameBits.Assert(oldRaised, raised, "SetHeight");

                var start = inputs.Vector(-50, 50);
                var direction = inputs.Chance(10) ? inputs.Vector(-0.0003f, 0.0003f) : inputs.UnitVector();
                var length = inputs.Float(0, 100);
                var ray = new Ray(start, direction, length);
                var oldRay = new OldRay(start, direction, length);

                var time = -5f;
                var oldTime = -5f;
                SameBits.Assert(OldPlaneExtensions.compute_time_of_intersection(plane, oldRay, ref oldTime), plane.ComputeTimeOfIntersection(ray, ref time), "ComputeTimeOfIntersection's result");
                SameBits.Assert(oldTime, time, "ComputeTimeOfIntersection");

                var box = MakeBox(inputs, out var oldBox);
                SameBits.Assert((int)OldPlaneExtensions.intersect_box(plane, oldBox), (int)plane.IntersectBox(box), "IntersectBox");

                var to = inputs.Position();
                var from = inputs.PositionNear(to);
                SameBits.Assert(
                    OldPlaneExtensions.LocalToGlobal(default, Inputs.Old(to), Inputs.Old(from), plane),
                    PlaneExtensions.LocalToGlobal(to, from, plane), "LocalToGlobal");
            }
        }

        [TestMethod]
        public void Rays_ComeOutAsTheServers()
        {
            var inputs = new Inputs(13);

            for (var i = 0; i < Rounds; i++)
            {
                var start = inputs.Vector(-50, 50);
                var offset = inputs.Chance(4) ? start + inputs.Vector(-0.0004f, 0.0004f) : inputs.Vector(-50, 50);

                var ray = new Ray(start, offset);
                var oldRay = new OldRay(start, offset);

                SameBits.Assert(oldRay.Point, ray.Point, "Ray.Point");
                SameBits.Assert(oldRay.Dir, ray.Dir, "Ray.Dir");
                SameBits.Assert(oldRay.Length, ray.Length, "Ray.Length");
            }
        }

        [TestMethod]
        public void Boxes_ComeOutAsTheServers()
        {
            var inputs = new Inputs(14);
            Span<Vector3> corners = stackalloc Vector3[BBox.CornerCount];

            for (var i = 0; i < Rounds; i++)
            {
                var box = MakeBox(inputs, out var oldBox);
                var point = inputs.Vector(-60, 60);

                SameBits.Assert(oldBox.Contains(point), box.Contains(point), "Contains");

                box.GetCorners(corners);
                var oldCorners = oldBox.GetCorners();
                for (var c = 0; c < BBox.CornerCount; c++)
                    SameBits.Assert(oldCorners[c], corners[c], "GetCorners");

                var grown = box;
                var oldGrown = Copy(oldBox);
                grown.AdjustBBox(point);
                oldGrown.AdjustBBox(point);
                AssertSame(oldGrown, grown, "AdjustBBox");

                var around = MakeBox(inputs, out var oldAround);
                box.BuildBoundingBox(ref around);
                oldBox.BuildBoundingBox(oldAround);
                AssertSame(oldAround, around, "BuildBoundingBox");

                var empty = box;
                var oldEmpty = Copy(oldBox);
                empty.InitForAdjustment();
                oldEmpty.InitForAdjustment();
                empty.AdjustBBox(point);
                oldEmpty.AdjustBBox(point);
                AssertSame(oldEmpty, empty, "InitForAdjustment");

                var fromPos = inputs.Position();
                var toPos = inputs.PositionNear(fromPos);

                var converted = box;
                var oldConverted = Copy(oldBox);
                converted.ConvertToGlobal(fromPos);
                oldConverted.ConvertToGlobal(Inputs.Old(fromPos));
                AssertSame(oldConverted, converted, "ConvertToGlobal");

                var global = default(BBox);
                var oldGlobal = new OldBBox();
                global.LocalToGlobal(box, fromPos, toPos);
                oldGlobal.LocalToGlobal(oldBox, Inputs.Old(fromPos), Inputs.Old(toPos));
                AssertSame(oldGlobal, global, "LocalToGlobal");

                var local = default(BBox);
                var oldLocal = new OldBBox();
                local.LocalToLocal(box, fromPos, toPos);
                oldLocal.LocalToLocal(oldBox, Inputs.Old(fromPos), Inputs.Old(toPos));
                AssertSame(oldLocal, local, "LocalToLocal");
            }
        }

        [TestMethod]
        public void ABoxsCenter_IsTheMiddleOfItsCorners()
        {
            // the retail client's answer; ACE.Server's physics answers half the box's size, so the two are not compared
            var box = new BBox(new Vector3(1, -6, 3), new Vector3(5, 2, 11));

            Assert.AreEqual(new Vector3(3, -2, 7), box.GetCenter());
        }

        [TestMethod]
        public void Spheres_ComeOutAsTheServers()
        {
            var inputs = new Inputs(15);
            var meetings = 0;

            for (var i = 0; i < Rounds; i++)
            {
                var sphere = new Sphere(inputs.Vector(-10, 10), inputs.Float(0, 5));
                var other = new Sphere(inputs.Vector(-10, 10), inputs.Float(0, 5));
                var oldSphere = new OldSphere(sphere.Center, sphere.Radius);
                var oldOther = new OldSphere(other.Center, other.Radius);

                SameBits.Assert(oldSphere.Intersects(oldOther), sphere.Intersects(other), "Intersects");
                SameBits.Assert(oldSphere.Equals(oldOther), sphere.Equals(other), "Equals");
                SameBits.Assert(oldSphere.Equals(new OldSphere(oldSphere)), sphere.Equals(sphere), "Equals itself");

                var disp = inputs.Vector(-10, 10);
                var radsum = inputs.Float(0, 10);
                SameBits.Assert(OldSphere.CollidesWithSphere(disp, radsum), Sphere.CollidesWithSphere(disp, radsum), "CollidesWithSphere");

                var movement = inputs.Chance(10) ? inputs.Vector(-0.01f, 0.01f) : inputs.Vector(-10, 10);

                // The server's physics answers the time with its sign turned around, where the library has retail's. The -1 of two spheres
                // that do not meet is the same on both sides, and so is the NaN that a NaN among the inputs gives.
                var oldMeeting = OldSphere.FindTimeOfCollision(movement, disp, radsum);
                var meeting = Sphere.FindTimeOfCollision(movement, disp, radsum);

                if (double.IsNaN(oldMeeting))
                    Assert.IsTrue(double.IsNaN(meeting), "FindTimeOfCollision with a NaN among the inputs");
                else if (oldMeeting != -1.0 || meeting != -1.0)
                {
                    SameBits.Assert(-oldMeeting, meeting, "FindTimeOfCollision, with the sign of the server's turned");
                    meetings++;
                }

                var start = inputs.Vector(-20, 20);
                var direction = inputs.Chance(10) ? inputs.Vector(-0.01f, 0.01f) : inputs.UnitVector();
                var ray = new Ray(start, direction, 100);
                var oldRay = new OldRay(start, direction, 100);

                SameBits.Assert(oldSphere.SphereIntersectsRay(oldRay, out var oldTime), sphere.SphereIntersectsRay(ray, out var time), "SphereIntersectsRay's result");
                SameBits.Assert(oldTime, time, "SphereIntersectsRay");
            }

            Console.WriteLine($"{meetings} spheres that meet");

            Assert.IsGreaterThan(1000, meetings);

            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DummySphere.Center, Sphere.Dummy.Center, "the dummy sphere's centre");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DummySphere.Radius, Sphere.Dummy.Radius, "the dummy sphere's radius");
        }

        /// <summary>
        /// A mover's second sphere touches one that its first is beside. The first can't come to rest on it: retail leaves the mover where it is,
        /// and the server's physics moves it to a height that is not a number.
        /// </summary>
        [TestMethod]
        public void AStepDownOntoASphereBesideTheMover_LeavesItWhereItIs()
        {
            var transition = Transition.MakeTransition();
            var path = transition.SpherePath;

            path.NumSphere = 2;
            path.GlobalSphere[0] = new Sphere(new Vector3(0, 0, 0.5f), 0.5f);
            path.GlobalSphere[1] = new Sphere(new Vector3(2, 0, 0.5f), 0.5f);
            path.StepDownAmt = 0.4f;
            path.WalkInterp = 1.0f;
            path.WalkableAllowance = PhysicsGlobals.LandingZ;

            var center = new Vector3(2.2f, 0, 0.3f);
            var disp = path.GlobalSphere[0].Center - center;

            Assert.AreEqual(TransitionState.OK, Sphere.StepSphereDown(center, 0.5f, transition, ref disp, 1.0f));
            Assert.AreEqual(1.0f, path.WalkInterp);
            Assert.AreEqual(0.5f, path.GlobalSphere[0].Center.Z);
            Assert.IsFalse(transition.CollisionInfo.ContactPlaneValid);

            Transition.Release(transition);
        }

        [TestMethod]
        public void Constants_AreTheServers()
        {
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.EPSILON, PhysicsGlobals.Epsilon, "Epsilon");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.EpsilonSq, PhysicsGlobals.EpsilonSq, "EpsilonSq");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.Gravity, PhysicsGlobals.Gravity, "Gravity");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DefaultFriction, PhysicsGlobals.DefaultFriction, "DefaultFriction");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DefaultElasticity, PhysicsGlobals.DefaultElasticity, "DefaultElasticity");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DefaultTranslucency, PhysicsGlobals.DefaultTranslucency, "DefaultTranslucency");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DefaultMass, PhysicsGlobals.DefaultMass, "DefaultMass");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DefaultScale, PhysicsGlobals.DefaultScale, "DefaultScale");
            SameBits.Assert((uint)global::ACE.Server.Physics.PhysicsGlobals.DefaultState, (uint)PhysicsGlobals.DefaultState, "DefaultState");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.MaxElasticity, PhysicsGlobals.MaxElasticity, "MaxElasticity");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.MaxVelocity, PhysicsGlobals.MaxVelocity, "MaxVelocity");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.MaxVelocitySquared, PhysicsGlobals.MaxVelocitySquared, "MaxVelocitySquared");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.SmallVelocity, PhysicsGlobals.SmallVelocity, "SmallVelocity");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.SmallVelocitySquared, PhysicsGlobals.SmallVelocitySquared, "SmallVelocitySquared");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.MinQuantum, PhysicsGlobals.MinQuantum, "MinQuantum");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.MaxQuantum, PhysicsGlobals.MaxQuantum, "MaxQuantum");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.HugeQuantum, PhysicsGlobals.HugeQuantum, "HugeQuantum");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.LandingZ, PhysicsGlobals.LandingZ, "LandingZ");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.FloorZ, PhysicsGlobals.FloorZ, "FloorZ");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DummySphereRadius, PhysicsGlobals.DummySphereRadius, "DummySphereRadius");
            SameBits.Assert(global::ACE.Server.Physics.PhysicsGlobals.DefaultStepHeight, PhysicsGlobals.DefaultStepHeight, "DefaultStepHeight");
        }

        private static Plane MakePlane(Inputs inputs)
        {
            // upright planes and planes through the tolerance are the branches worth meeting often
            var normal = inputs.Chance(5) ? new Vector3(inputs.Plain(-1, 1), inputs.Plain(-1, 1), inputs.Float(-0.0004f, 0.0004f)) : inputs.UnitVector();

            return new Plane(normal, inputs.Float(-50, 50));
        }

        private static BBox MakeBox(Inputs inputs, out OldBBox oldBox)
        {
            var min = inputs.Vector(-50, 50);
            var max = min + inputs.Vector(0, 20);

            oldBox = new OldBBox { Min = min, Max = max };

            return new BBox(min, max);
        }

        private static OldBBox Copy(OldBBox box)
        {
            return new OldBBox { Min = box.Min, Max = box.Max };
        }

        private static void AssertSame(OldBBox expected, BBox actual, string what)
        {
            SameBits.Assert(expected.Min, actual.Min, what + ".Min");
            SameBits.Assert(expected.Max, actual.Max, what + ".Max");
        }
    }
}
