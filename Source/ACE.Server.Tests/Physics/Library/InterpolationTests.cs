using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using TransientStateFlags = global::ACE.Physics.Common.TransientStateFlags;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library's objects are brought to the places they are reported at, as a client brings the objects the server tells it about.<para />
    /// There is nothing to compare with: ACE.Server's physics has the code but cannot run it. These tests show that it works, not that it
    /// does what the client does.
    /// </summary>
    [TestClass]
    public class InterpolationTests
    {
        private const double Tick = 1.0 / 60;
        private const uint Human = 0x02000001;
        private const uint HumanMotionTable = 0x09000001;

        private PhysicsWorld world;
        private double now;
        private uint nextId;
        private List<PhysicsObj> objects;

        [TestInitialize]
        public void SetUp()
        {
            world = Worlds.Require();

            now = 700_000_000.0;
            world.CurrentTime = now;

            nextId = 0x80020100;
            objects = new List<PhysicsObj>();
        }

        [TestCleanup]
        public void TearDown()
        {
            // without the dat files SetUp ends before there is a list
            if (objects == null)
                return;

            foreach (var obj in objects)
                obj.DestroyObject();
        }

        [TestMethod]
        public void AnObjectWalksToAPlaceNearby()
        {
            var trials = 0;
            var arrived = 0;

            foreach (var obj in PlaceOnOpenLand(20))
            {
                var goal = Ahead(obj, 3.0f);

                if (goal == null)
                    continue;

                trials++;

                obj.InterpolateTo(goal.Value, keepHeading: false);

                Assert.IsTrue(obj.IsInterpolating(), "nothing was queued");

                var before = obj.Position.Distance(goal.Value);

                Simulate(obj, 0.2);

                // it walks: it is not put there at once
                Assert.IsLessThan(before, obj.Position.Distance(goal.Value));
                Assert.IsGreaterThan(0.5f, obj.Position.Distance(goal.Value));

                Simulate(obj, 4.0);

                if (!obj.IsInterpolating() && obj.Position.Distance(goal.Value) < 0.25f)
                    arrived++;
            }

            Console.WriteLine($"{arrived} of {trials} arrived");

            Assert.IsGreaterThan(9, trials);
            Assert.IsGreaterThan(trials * 8 / 10, arrived);
        }

        /// <summary>
        /// The way to the place is worked out in the object's own space, so it must hold for an object that faces any way.
        /// </summary>
        [TestMethod]
        public void AnObjectThatIsTurned_WalksToAPlaceNearby()
        {
            var trials = 0;
            var arrived = 0;
            var heading = 40.0f;

            foreach (var obj in PlaceOnOpenLand(20))
            {
                var place = Ahead(obj, 3.0f);

                if (place == null)
                    continue;

                trials++;

                // the object faces one way, and the place is reported with a heading of its own
                heading += 67.0f;
                obj.SetHeading(heading, true);

                var goal = place.Value;

                goal.Frame.SetHeading(heading + 120.0f);

                obj.InterpolateTo(goal, keepHeading: false);

                var before = obj.Position.Distance(goal);

                Simulate(obj, 0.2);

                // it walks towards the place, and is not put there
                Assert.IsLessThan(before - 0.2f, obj.Position.Distance(goal), $"heading {heading % 360.0f}");
                Assert.IsGreaterThan(0.5f, obj.Position.Distance(goal));

                Simulate(obj, 4.0);

                if (!obj.IsInterpolating() && obj.Position.Distance(goal) < 0.25f)
                {
                    arrived++;

                    var turn = Math.Abs(obj.GetHeading() - goal.Frame.GetHeading());

                    Assert.IsLessThan(0.5f, Math.Min(turn, 360.0f - turn), "it does not face as the place was reported");
                }
            }

            Console.WriteLine($"{arrived} of {trials} arrived");

            Assert.IsGreaterThan(9, trials);
            Assert.IsGreaterThan(trials * 8 / 10, arrived);
        }

        [TestMethod]
        public void AnObjectIsPutAtAPlaceFarAway()
        {
            var trials = 0;
            var arrived = 0;

            // outdoors an object is walked to a place up to a hundred metres away
            foreach (var obj in PlaceOnOpenLand(20, x: 30.0f))
            {
                var goal = Ahead(obj, 130.0f, anySlope: true);

                if (goal == null)
                    continue;

                trials++;

                obj.InterpolateTo(goal.Value, keepHeading: false);

                // an update needs a thirtieth of a second to have passed
                Simulate(obj, 0.1);

                if (!obj.IsInterpolating() && obj.Position.Distance(goal.Value) < 2.0f)
                    arrived++;
            }

            Console.WriteLine($"{arrived} of {trials} were put there");

            Assert.IsGreaterThan(9, trials);
            Assert.IsGreaterThan(trials * 8 / 10, arrived);
        }

        [TestMethod]
        public void AnObjectKeepsItsHeadingWhenAskedTo()
        {
            var trials = 0;

            foreach (var obj in PlaceOnOpenLand(12))
            {
                var goal = Ahead(obj, 2.0f);

                if (goal == null)
                    continue;

                var turned = goal.Value;

                turned.Frame.SetHeading(obj.GetHeading() + 90.0f);

                var heading = obj.GetHeading();

                obj.InterpolateTo(turned, keepHeading: true);

                Simulate(obj, 4.0);

                if (obj.IsInterpolating())
                    continue;

                trials++;

                Assert.AreEqual(heading, obj.GetHeading(), 0.01f, "the heading changed");
            }

            Assert.IsGreaterThan(5, trials);
        }

        /// <summary>
        /// Humans standing on land without buildings, one a landblock, each at rest on the ground.
        /// </summary>
        private List<PhysicsObj> PlaceOnOpenLand(int count, float x = 96.0f)
        {
            var placed = new List<PhysicsObj>();

            foreach (var sample in Worlds.Samples().Where(s => s.Buildings == 0 && s.Cells == 0))
            {
                if (placed.Count >= count)
                    break;

                var landblock = world.GetLandblock(sample.Id);

                if (landblock == null)
                    continue;

                var point = new Vector3(x, 96.0f, 0);

                point.Z = landblock.GetZ(point) + 0.05f;

                var obj = new PhysicsObj(world);

                obj.MakeAnimObject(Human, true);
                obj.SetObjectId(nextId++);
                obj.SetMotionTableId(HumanMotionTable);
                obj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;

                var cellId = LandDefs.GetOutdoorCell(sample.Id, point);

                obj.Position.Cell = cellId;

                if (!obj.EnterWorld(new WorldPosition(cellId, point, Quaternion.Identity)) || obj.CurCell == null)
                {
                    obj.DestroyObject();
                    continue;
                }

                objects.Add(obj);

                Simulate(obj, 1.0);

                if ((obj.TransientState & TransientStateFlags.OnWalkable) != 0)
                    placed.Add(obj);
            }

            return placed;
        }

        /// <summary>
        /// A place on the ground a distance to the east of the object, or null when the ground there is not for walking.
        /// </summary>
        private WorldPosition? Ahead(PhysicsObj obj, float distance, bool anySlope = false)
        {
            var landblock = world.GetLandblock(obj.Position.Cell | 0xFFFF);
            var point = obj.Position.Frame.Origin + new Vector3(distance, 0, 0);

            if (point.X >= 190.0f)
                return null;

            point.Z = landblock.GetZ(point);

            // a steep way is no walk
            if (!anySlope && Math.Abs(point.Z - obj.Position.Frame.Origin.Z) > distance * 0.3f)
                return null;

            return new WorldPosition(LandDefs.GetOutdoorCell(obj.Position.Cell | 0xFFFF, point), point, obj.Position.Frame.Orientation);
        }

        private void Simulate(PhysicsObj obj, double seconds)
        {
            var steps = (int)Math.Ceiling(seconds / Tick);

            for (var step = 0; step < steps; step++)
            {
                now += Tick;
                world.CurrentTime = now;

                obj.UpdateObject();
            }
        }
    }
}
