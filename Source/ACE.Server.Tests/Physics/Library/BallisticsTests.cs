using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Physics.Common;

using OldEncumbranceSystem = global::ACE.Server.Physics.Common.EncumbranceSystem;
using OldTrajectory = global::ACE.Server.Physics.Trajectory;
using OldTrajectory2 = global::ACE.Server.Physics.Trajectory2;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library's launch velocities and burden rules against those of ACE.Server's physics: the same floats, bit for bit.
    /// </summary>
    [TestClass]
    public class BallisticsTests
    {
        private const int Rounds = 200_000;

        [TestMethod]
        public void AStillTarget_IsAimedAtAsTheServerDoes()
        {
            var inputs = new Inputs(71);
            var found = new int[3];

            for (var i = 0; i < Rounds; i++)
            {
                Case(inputs, i, out var origin, out var target, out _, out var speed, out var gravity);

                var expected = OldTrajectory.solve_ballistic_arc(origin, speed, target, gravity, out var oldLow, out var oldHigh, out var oldLowTime, out var oldHighTime);
                var actual = Ballistics.SolveArc(origin, speed, target, gravity, out var low, out var high, out var lowTime, out var highTime);

                var what = $"round {i}: from {origin} to {target} at {speed}, gravity {gravity}";

                SameBits.Assert(expected, actual, what + ": arcs");
                SameBits.Assert(oldLow, low, what + ": low arc");
                SameBits.Assert(oldHigh, high, what + ": high arc");
                SameBits.Assert(oldLowTime, lowTime, what + ": time of the low arc");
                SameBits.Assert(oldHighTime, highTime, what + ": time of the high arc");

                found[actual]++;
            }

            Assert.IsGreaterThan(Rounds / 20, found[0], "few targets were out of reach");
            Assert.IsGreaterThan(Rounds / 20, found[2], "few targets had two arcs");
        }

        [TestMethod]
        public void AMovingTarget_IsAimedAtAsTheServerDoes()
        {
            var inputs = new Inputs(72);
            var found = new int[3];

            for (var i = 0; i < Rounds; i++)
            {
                Case(inputs, i, out var origin, out var target, out var targetVelocity, out var speed, out var gravity);

                var expected = OldTrajectory.solve_ballistic_arc(origin, speed, target, targetVelocity, gravity, out var oldFirst, out var oldSecond, out var oldTime);
                var actual = Ballistics.SolveArc(origin, speed, target, targetVelocity, gravity, out var first, out var second, out var time);

                var what = $"round {i}: from {origin} to {target} moving {targetVelocity} at {speed}, gravity {gravity}";

                SameBits.Assert(expected, actual, what + ": velocities");
                SameBits.Assert(oldFirst, first, what + ": first");
                SameBits.Assert(oldSecond, second, what + ": second");
                SameBits.Assert(oldTime, time, what + ": time");

                found[actual]++;
            }

            var counts = $"none {found[0]}, one {found[1]}, two {found[2]}";

            Assert.IsGreaterThan(Rounds / 50, found[0], counts);
            Assert.IsGreaterThan(200, found[1], counts);
            Assert.IsGreaterThan(Rounds / 50, found[2], counts);
        }

        [TestMethod]
        public void TheLaunchesThatChanceDoesNotFind_AreSolvedAsTheServerDoes()
        {
            // the one arc at the far end of the reach, where the low arc and the high arc are the same
            var origin = Vector3.Zero;
            var target = new Vector3(4.0f, 0, 0);

            var expected = OldTrajectory.solve_ballistic_arc(origin, 2.0f, target, 1.0f, out var oldLow, out var oldHigh, out var oldLowTime, out var oldHighTime);
            var actual = Ballistics.SolveArc(origin, 2.0f, target, 1.0f, out var low, out var high, out var lowTime, out var highTime);

            Assert.AreEqual(1, actual);
            SameBits.Assert(expected, actual, "one arc: arcs");
            SameBits.Assert(oldLow, low, "one arc: low arc");
            SameBits.Assert(oldHigh, high, "one arc: high arc");
            SameBits.Assert(oldLowTime, lowTime, "one arc: time of the low arc");
            SameBits.Assert(oldHighTime, highTime, "one arc: time of the high arc");
            SameBits.Assert(Vector3.Zero, high, "one arc: no high arc");

            // a target at the launch point that falls: the equation's solutions are not numbers, and are no velocities
            origin = new Vector3(1.0f, 2.0f, 3.0f);

            var falling = new Vector3(0, 0, -2.0f);

            expected = OldTrajectory.solve_ballistic_arc(origin, 1.0f, origin, falling, 2.0f, out var oldFirst, out var oldSecond, out var oldTime);
            actual = Ballistics.SolveArc(origin, 1.0f, origin, falling, 2.0f, out var first, out var second, out var time);

            Assert.AreEqual(0, actual);
            SameBits.Assert(expected, actual, "falling target: velocities");
            SameBits.Assert(oldFirst, first, "falling target: first");
            SameBits.Assert(oldSecond, second, "falling target: second");
            SameBits.Assert(oldTime, time, "falling target: time");
        }

        [TestMethod]
        public void AProjectileOfAGivenGroundSpeed_IsAimedAsTheServerDoes()
        {
            var inputs = new Inputs(73);
            var solved = 0;

            for (var i = 0; i < Rounds; i++)
            {
                Case(inputs, i, out var origin, out var target, out var targetVelocity, out var speed, out var gravity);

                var expected = OldTrajectory.solve_ballistic_arc_lateral(origin, speed, target, targetVelocity, gravity, out Vector3 oldVelocity, out float oldTime, out Vector3 oldImpact);
                var actual = Ballistics.SolveLateralArc(origin, speed, target, targetVelocity, gravity, out var velocity, out var time, out var impact);

                var what = $"round {i}: from {origin} to {target} moving {targetVelocity} at {speed}, gravity {gravity}";

                SameBits.Assert(expected, actual, what + ": solved");
                SameBits.Assert(oldVelocity, velocity, what + ": velocity");
                SameBits.Assert(oldTime, time, what + ": time");
                SameBits.Assert(oldImpact, impact, what + ": impact point");

                if (actual)
                    solved++;
            }

            Assert.IsGreaterThan(Rounds / 4, solved);
            Assert.IsGreaterThan(Rounds / 20, Rounds - solved, "few targets were out of reach");
        }

        [TestMethod]
        public void TheOtherWayToAim_GivesWhatTheServersDoes()
        {
            var inputs = new Inputs(74);
            var aimed = 0;

            for (var i = 0; i < Rounds; i++)
            {
                Case(inputs, i, out var origin, out var target, out var targetVelocity, out var speed, out _);

                var useGravity = inputs.Chance(2);

                var expected = OldTrajectory2.CalculateTrajectory(origin, target, targetVelocity, speed, useGravity);
                var actual = Ballistics.SolveIntercept(origin, target, targetVelocity, speed, useGravity);

                SameBits.Assert(expected, actual, $"round {i}: from {origin} to {target} moving {targetVelocity} at {speed}, gravity {useGravity}");

                if (actual.IsValid() && actual != Vector3.Zero)
                    aimed++;
            }

            Assert.IsGreaterThan(Rounds / 4, aimed);
        }

        [TestMethod]
        public void Burden_IsWhatTheServersIs()
        {
            var inputs = new Inputs(75);

            for (var strength = -5; strength <= 600; strength++)
            {
                for (var augmentations = -3; augmentations <= 8; augmentations++)
                    Assert.AreEqual(OldEncumbranceSystem.EncumbranceCapacity(strength, augmentations), EncumbranceSystem.EncumbranceCapacity(strength, augmentations));
            }

            for (var i = 0; i < Rounds; i++)
            {
                var capacity = inputs.Int(100_000) - 500;
                var encumbrance = inputs.Int(250_000) - 500;

                var expected = OldEncumbranceSystem.GetBurden(capacity, encumbrance);
                var actual = EncumbranceSystem.GetBurden(capacity, encumbrance);

                SameBits.Assert(expected, actual, $"burden of {encumbrance} with capacity {capacity}");
                SameBits.Assert(OldEncumbranceSystem.GetBurdenMod(expected), EncumbranceSystem.GetBurdenMod(actual), $"modifier of burden {actual}");

                var burden = inputs.Float(-1.0f, 4.0f);

                SameBits.Assert(OldEncumbranceSystem.GetBurdenMod(burden), EncumbranceSystem.GetBurdenMod(burden), $"modifier of burden {burden}");
            }
        }

        // a launch as the game makes them, and every 16th round one of the awkward ones
        private static void Case(Inputs inputs, int round, out Vector3 origin, out Vector3 target, out Vector3 targetVelocity, out float speed, out float gravity)
        {
            origin = inputs.Vector(-100.0f, 100.0f);
            target = origin + inputs.Vector(-60.0f, 60.0f);
            targetVelocity = inputs.Vector(-12.0f, 12.0f);
            speed = inputs.Float(0.5f, 60.0f);
            gravity = 9.8f;

            switch (round % 16)
            {
                case 0:
                    target = origin;
                    break;

                case 1:
                    // straight up or down
                    target = origin + new Vector3(0, 0, inputs.Float(-30.0f, 30.0f));
                    break;

                case 2:
                    speed = 0;
                    break;

                case 3:
                    speed = -speed;
                    break;

                case 4:
                    gravity = 0;
                    break;

                case 5:
                    gravity = -9.8f;
                    break;

                case 6:
                    targetVelocity = Vector3.Zero;
                    break;

                case 7:
                    // too slow to have a direction
                    targetVelocity = inputs.PlainVector(-0.0001f, 0.0001f);
                    break;

                case 8:
                    // as fast as the projectile
                    targetVelocity = inputs.UnitVector() * speed;
                    break;

                case 9:
                    targetVelocity *= 10.0f;
                    break;

                case 10:
                    target = origin + inputs.Vector(-2000.0f, 2000.0f);
                    break;

                case 11:
                    gravity = inputs.Float(0.1f, 30.0f);
                    break;

                case 12:
                    targetVelocity.Z = 0;
                    break;

                case 13:
                    target.Z = origin.Z;
                    break;
            }
        }
    }
}
