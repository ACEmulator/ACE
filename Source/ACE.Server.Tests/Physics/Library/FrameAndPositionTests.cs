using System;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using NewLandDefs = global::ACE.Physics.Common.LandDefs;
using OldFrame = global::ACE.Server.Physics.Animation.AFrame;
using OldFrameExtensions = global::ACE.Server.Physics.Animation.AFrameExtensions;
using OldLandDefs = global::ACE.Server.Physics.Common.LandDefs;
using OldPosition = global::ACE.Server.Physics.Common.Position;
using Sphere = global::ACE.Physics.Common.Sphere;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// ACE.Entity's WorldFrame and WorldPosition against the AFrame and Position of ACE.Server's physics: the same input, the same floats.
    /// </summary>
    [TestClass]
    public class FrameAndPositionTests
    {
        private const int Rounds = 20000;

        [TestMethod]
        public void Frame_ConvertsPointsAndDirectionsAsTheServerDoes()
        {
            var inputs = new Inputs(1);

            for (var i = 0; i < Rounds; i++)
            {
                var frame = inputs.Frame();
                var other = inputs.Frame();
                var point = inputs.Vector(-300, 300);
                var scale = inputs.Vector(0, 3);

                var oldFrame = Inputs.Old(frame);
                var oldOther = Inputs.Old(other);

                SameBits.Assert(OldFrame.Combine(oldFrame, oldOther), WorldFrame.Combine(frame, other), "Combine");

                var oldScaled = new OldFrame();
                OldFrameExtensions.Combine(ref oldScaled, oldFrame, oldOther, scale);
                SameBits.Assert(oldScaled, WorldFrame.Combine(frame, other, scale), "Combine with a scale");

                SameBits.Assert(oldFrame.GlobalToLocal(point), frame.GlobalToLocal(point), "GlobalToLocal");
                SameBits.Assert(oldFrame.GlobalToLocalVec(point), frame.GlobalToLocalVec(point), "GlobalToLocalVec");
                SameBits.Assert(oldFrame.LocalToGlobal(point), frame.LocalToGlobal(point), "LocalToGlobal");
                SameBits.Assert(oldFrame.LocalToGlobalVec(point), frame.LocalToGlobalVec(point), "LocalToGlobalVec");

                SameBits.Assert(oldFrame.IsValid(), frame.IsValid(), "IsValid");
                SameBits.Assert(oldFrame.IsValidExceptForHeading(), frame.IsValidExceptForHeading(), "IsValidExceptForHeading");
                SameBits.Assert(oldFrame.Equals(oldOther), frame.IsSamePlace(other), "IsSamePlace");
            }
        }

        [TestMethod]
        public void Frame_ReadsAndSetsHeadingsAsTheServerDoes()
        {
            var inputs = new Inputs(2);

            for (var i = 0; i < Rounds; i++)
            {
                var frame = inputs.Frame();
                var oldFrame = Inputs.Old(frame);

                SameBits.Assert(oldFrame.get_heading(), frame.GetHeading(), "GetHeading");
                SameBits.Assert(oldFrame.get_vector_heading(), frame.GetVectorHeading(), "GetVectorHeading");

                var degrees = inputs.Float(-720, 720);
                var turned = frame;
                var oldTurned = oldFrame;
                turned.SetHeading(degrees);
                OldFrameExtensions.set_heading(ref oldTurned, degrees);
                SameBits.Assert(oldTurned, turned, "SetHeading");

                var direction = inputs.Vector(-2, 2);
                turned = frame;
                oldTurned = oldFrame;
                turned.SetVectorHeading(direction);
                OldFrameExtensions.set_vector_heading(ref oldTurned, direction);
                SameBits.Assert(oldTurned, turned, "SetVectorHeading");

                SameBits.Assert(global::ACE.Server.Physics.Extensions.Vector3Extensions.get_heading(direction), direction.GetHeading(), "a vector's GetHeading");
            }
        }

        [TestMethod]
        public void Frame_TurnsAndBlendsAsTheServerDoes()
        {
            var inputs = new Inputs(3);

            for (var i = 0; i < Rounds; i++)
            {
                var frame = inputs.Frame();
                var other = inputs.Frame();
                var angles = inputs.Chance(10) ? Vector3.Zero : inputs.Vector(-4, 4);
                var orientation = inputs.Orientation();
                var t = inputs.Float(0, 1);

                var oldFrame = Inputs.Old(frame);
                var oldOther = Inputs.Old(other);

                var changed = frame;
                var oldChanged = oldFrame;
                changed.Rotate(angles);
                OldFrameExtensions.Rotate(ref oldChanged, angles);
                SameBits.Assert(oldChanged, changed, "Rotate by angles");

                changed = frame;
                oldChanged = oldFrame;
                changed.GRotate(angles);
                OldFrameExtensions.GRotate(ref oldChanged, angles);
                SameBits.Assert(oldChanged, changed, "GRotate");

                changed = frame;
                oldChanged = oldFrame;
                changed.Rotate(orientation);
                OldFrameExtensions.Rotate(ref oldChanged, orientation);
                SameBits.Assert(oldChanged, changed, "Rotate by an orientation");

                changed = frame;
                oldChanged = oldFrame;
                changed.SetRotate(orientation);
                OldFrameExtensions.set_rotate(ref oldChanged, orientation);
                SameBits.Assert(oldChanged, changed, "SetRotate");

                changed = frame;
                oldChanged = oldFrame;
                changed.Subtract(other);
                OldFrameExtensions.Subtract(ref oldChanged, oldOther);
                SameBits.Assert(oldChanged, changed, "Subtract");

                changed = frame;
                oldChanged = oldFrame;
                changed.InterpolateOrigin(frame, other, t);
                changed.InterpolateRotation(frame, other, t);
                OldFrameExtensions.InterpolateOrigin(ref oldChanged, oldFrame, oldOther, t);
                OldFrameExtensions.InterpolateRotation(ref oldChanged, oldFrame, oldOther, t);
                SameBits.Assert(oldChanged, changed, "Interpolate");

                SameBits.Assert(OldFrame.get_rotate_offset(angles), WorldFrame.GetRotateOffset(angles), "GetRotateOffset");
            }
        }

        [TestMethod]
        public void Position_MeasuresAcrossLandblocksAsTheServerDoes()
        {
            var inputs = new Inputs(4);

            for (var i = 0; i < Rounds; i++)
            {
                var position = inputs.Position();
                var other = inputs.PositionNear(position);
                var point = inputs.Vector(-30, 30);

                var oldPosition = Inputs.Old(position);
                var oldOther = Inputs.Old(other);

                SameBits.Assert(OldLandDefs.GetBlockOffset(position.Cell, other.Cell), WorldPosition.GetBlockOffset(position.Cell, other.Cell), "GetBlockOffset");

                SameBits.Assert(oldPosition.LocalToLocal(oldOther, point), position.LocalToLocal(other, point), "LocalToLocal");
                SameBits.Assert(oldPosition.LocalToGlobal(point), position.LocalToGlobal(point), "LocalToGlobal");
                SameBits.Assert(oldPosition.LocalToGlobal(oldOther, point), position.LocalToGlobal(other, point), "LocalToGlobal from a position");
                SameBits.Assert(oldPosition.LocalToGlobalVec(point), position.LocalToGlobalVec(point), "LocalToGlobalVec");
                SameBits.Assert(oldPosition.GlobalToLocalVec(point), position.GlobalToLocalVec(point), "GlobalToLocalVec");

                SameBits.Assert(oldPosition.GetOffset(oldOther), position.GetOffset(other), "GetOffset");
                SameBits.Assert(oldPosition.GetOffset(oldOther, point), position.GetOffset(other, point), "GetOffset to a point");
                SameBits.Assert(oldPosition.Distance(oldOther), position.Distance(other), "Distance");
                SameBits.Assert(oldPosition.DistanceSquared(oldOther), position.DistanceSquared(other), "DistanceSquared");
                SameBits.Assert(oldPosition.Distance2DSquared(oldOther), position.Distance2DSquared(other), "Distance2DSquared");

                SameBits.Assert(oldPosition.heading(oldOther), position.Heading(other), "Heading");
                SameBits.Assert(oldPosition.heading_diff(oldOther), position.HeadingDiff(other), "HeadingDiff");

                SameBits.Assert(oldPosition.Equals(oldOther), position.IsSamePlace(other), "IsSamePlace");
                SameBits.Assert(oldPosition.Equals(new OldPosition(oldPosition)), position.IsSamePlace(position), "IsSamePlace with itself");

                SameBits.Assert(oldPosition.ToString(), position.ToString(), "ToString");
                SameBits.Assert(oldPosition.ShortLoc(), position.ShortLoc(), "ShortLoc");

                var subtracted = position;
                var oldSubtracted = new OldPosition(oldPosition);
                SameBits.Assert(oldSubtracted.Subtract(oldOther), subtracted.Subtract(other), "Subtract's result");
                SameBits.Assert(oldSubtracted, subtracted, "Subtract");
            }
        }

        [TestMethod]
        public void Position_MeasuresCylindersAndQuadrantsAsTheServerDoes()
        {
            var inputs = new Inputs(5);

            for (var i = 0; i < Rounds; i++)
            {
                var position = inputs.Position();
                var other = inputs.PositionNear(position);

                // close together half of the time, so that every branch of the cylinder distance is taken
                if (inputs.Chance(2))
                    other = new WorldPosition(position.Cell, new WorldFrame(position.Frame.Origin + inputs.Vector(-3, 3), other.Frame.Orientation));

                var radius = inputs.Float(0, 3);
                var height = inputs.Float(0, 3);
                var otherRadius = inputs.Float(0, 3);
                var otherHeight = inputs.Float(0, 3);

                var oldPosition = Inputs.Old(position);
                var oldOther = Inputs.Old(other);

                SameBits.Assert(
                    OldPosition.CylinderDistance(radius, height, oldPosition, otherRadius, otherHeight, oldOther),
                    WorldPosition.CylinderDistance(radius, height, position, otherRadius, otherHeight, other), "CylinderDistance");

                SameBits.Assert(
                    OldPosition.CylinderDistanceSq(radius, height, oldPosition, otherRadius, otherHeight, oldOther),
                    WorldPosition.CylinderDistanceSq(radius, height, position, otherRadius, otherHeight, other), "CylinderDistanceSq");

                SameBits.Assert(
                    OldPosition.CylinderDistanceNoZ(radius, oldPosition, otherRadius, oldOther),
                    WorldPosition.CylinderDistanceNoZ(radius, position, otherRadius, other), "CylinderDistanceNoZ");

                SameBits.Assert((int)oldPosition.DetermineQuadrant(height, oldOther), (int)position.DetermineQuadrant(height, other), "DetermineQuadrant");

                var left = new Vector2(inputs.Float(-1, 1), inputs.Float(-1, 1));
                var right = new Vector2(inputs.Float(-1, 1), inputs.Float(-1, 1));
                var attackHeight = inputs.Float(-0.5f, 3);

                // Retail's rule, which the server's physics lacks: an attacker whose centre is further above or below the target's than the
                // two radii together strikes nothing. The other rules of retail's are in SphereAttack_HasRetailsRulesWhereTheServerHasOthers.
                var apart = Math.Abs(other.LocalToLocal(position, Vector3.Zero).Z) > radius + otherRadius;

                var struck = Sphere.Attack(position, radius, height, other, left, right, otherRadius, attackHeight);

                if (apart)
                    Assert.AreEqual(Quadrant.None, struck, "Sphere.Attack of two that are apart in height");
                else
                    SameBits.Assert((int)global::ACE.Server.Physics.Sphere.Attack(oldPosition, radius, height, oldOther, left, right, otherRadius, attackHeight), (int)struck, "Sphere.Attack");
            }
        }

        /// <summary>
        /// Where the server's physics has another rule than retail's CSphere::attack, the library has retail's.
        /// </summary>
        [TestMethod]
        public void SphereAttack_HasRetailsRulesWhereTheServerHasOthers()
        {
            const uint cell = 0xA9B40001;

            var target = new WorldPosition(cell, new WorldFrame(new Vector3(100, 100, 50), Quaternion.Identity));

            // A target 3 m high, both radii 1 m, and a sweep that takes in every direction, so that only the attacker's place counts.
            Quadrant Strike(Vector3 offset, float attackHeight)
            {
                var attacker = new WorldPosition(cell, new WorldFrame(target.Frame.Origin + offset, Quaternion.Identity));

                return Sphere.Attack(target, 1.0f, 3.0f, attacker, Vector2.Zero, Vector2.Zero, 1.0f, attackHeight);
            }

            // an attacker that is neither left nor right of the target strikes its right, and one neither in front of it nor behind it its front
            Assert.AreEqual(Quadrant.Right | Quadrant.Front | Quadrant.Medium, Strike(new Vector3(0, 1, 0), 1.5f));
            Assert.AreEqual(Quadrant.Right | Quadrant.Back | Quadrant.Medium, Strike(new Vector3(0, -1, 0), 1.5f));
            Assert.AreEqual(Quadrant.Right | Quadrant.Front | Quadrant.Medium, Strike(new Vector3(1, 0, 0), 1.5f));
            Assert.AreEqual(Quadrant.Left | Quadrant.Front | Quadrant.Medium, Strike(new Vector3(-1, 0, 0), 1.5f));

            // low ends at 0.333333 of the target's height and high begins at 0.666667 of it, where a third and two thirds would give low and high
            Assert.AreEqual(Quadrant.Right | Quadrant.Front | Quadrant.Medium, Strike(new Vector3(1, 1, 0), 0.9999995f));
            Assert.AreEqual(Quadrant.Right | Quadrant.Front | Quadrant.Medium, Strike(new Vector3(1, 1, 0), 2.0000005f));

            // further apart in height than the two radii together, nothing is struck
            Assert.AreEqual(Quadrant.Right | Quadrant.Front | Quadrant.Medium, Strike(new Vector3(1, 1, 2), 1.5f));
            Assert.AreEqual(Quadrant.None, Strike(new Vector3(1, 1, 2.001f), 1.5f));
            Assert.AreEqual(Quadrant.None, Strike(new Vector3(1, 1, -2.001f), 1.5f));
        }

        [TestMethod]
        public void Position_LeavesItsLandblockAsTheServerDoes()
        {
            var inputs = new Inputs(6);

            for (var i = 0; i < Rounds; i++)
            {
                // an origin up to two landblocks outside its own, and a share of cells that are indoors, zero or out of range
                var cell = inputs.Chance(10) ? (uint)inputs.Int(int.MaxValue) : inputs.Chance(20) ? 0u : inputs.Cell();
                var origin = new Vector3(inputs.Float(-400, 600), inputs.Float(-400, 600), inputs.Float(-10, 300));

                var position = new WorldPosition(cell, origin, Quaternion.Identity);
                var oldPosition = Inputs.Old(position);

                SameBits.Assert(OldLandDefs.AdjustToOutside(oldPosition), NewLandDefs.AdjustToOutside(ref position), "AdjustToOutside's result");
                SameBits.Assert(oldPosition, position, "AdjustToOutside");

                var inside = new Vector3(inputs.Plain(0, 192), inputs.Plain(0, 192), 0);
                var oldInside = new OldPosition(cell, new OldFrame(inside, Quaternion.Identity));
                SameBits.Assert(oldInside.GetOutdoorCell(cell), NewLandDefs.GetOutdoorCell(cell, inside), "GetOutdoorCell");

                var radius = inputs.Float(0, 5);
                SameBits.Assert(OldLandDefs.InBlock(origin, radius), NewLandDefs.InBlock(origin, radius), "InBlock");
            }
        }

        [TestMethod]
        public void LandDefs_NumbersTheLandAsTheServerDoes()
        {
            var inputs = new Inputs(7);

            for (var i = 0; i < Rounds * 5; i++)
            {
                // every landblock byte, and cells around each edge of the numbering
                var cell = (uint)inputs.Int(256) << 24 | (uint)inputs.Int(256) << 16;

                cell |= inputs.Int(4) switch
                {
                    0 => (uint)inputs.Int(70),
                    1 => (uint)(0xF8 + inputs.Int(0x20)),
                    2 => (uint)(0xFFF0 + inputs.Int(0x10)),
                    _ => (uint)inputs.Int(0x10000)
                };

                SameBits.Assert(OldLandDefs.cell_in_range(cell & 0xFFFF), NewLandDefs.CellInRange(cell & 0xFFFF), "CellInRange");
                SameBits.Assert(OldLandDefs.inbound_valid_cellid(cell), NewLandDefs.InboundValidCellId(cell), "InboundValidCellId");

                AssertSame(OldLandDefs.blockid_to_lcoord(cell), NewLandDefs.BlockIdToLcoord(cell), "BlockIdToLcoord");
                AssertSame(OldLandDefs.gid_to_lcoord(cell), NewLandDefs.GidToLcoord(cell), "GidToLcoord");
                AssertSame(OldLandDefs.gid_to_lcoord(cell, false), NewLandDefs.GidToLcoord(cell, false), "GidToLcoord for any cell");

                var x = inputs.Float(-300, 500);
                var y = inputs.Float(-300, 500);
                AssertSame(OldLandDefs.get_outside_lcoord(cell, x, y), NewLandDefs.GetOutsideLcoord(cell, x, y), "GetOutsideLcoord");

                var lx = inputs.Float(-10, 2100);
                var ly = inputs.Float(-10, 2100);
                SameBits.Assert(OldLandDefs.lcoord_to_gid(lx, ly), NewLandDefs.LcoordToGid(lx, ly), "LcoordToGid");
            }
        }

        private static void AssertSame(Vector2? expected, Vector2? actual, string what)
        {
            SameBits.Assert(expected.HasValue, actual.HasValue, what + " has a value");

            if (expected.HasValue)
            {
                SameBits.Assert(expected.Value.X, actual.Value.X, what + ".X");
                SameBits.Assert(expected.Value.Y, actual.Value.Y, what + ".Y");
            }
        }
    }
}
