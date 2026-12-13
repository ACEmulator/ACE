using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Physics;
using ACE.Server.Physics.Extensions;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class TrajectoryTests
    {
        private const float Gravity = 9.8f;

        /// <summary>
        /// A close target that moves about as fast as the projectile: the quartic has two real roots, not four
        /// </summary>
        [TestMethod]
        public void Trajectory_MovingTarget_TwoRoots()
        {
            var origin = Vector3.Zero;
            var target = new Vector3(5, 0, 0);
            var targetVelocity = new Vector3(-10, -4, 4);

            var numSolutions = Trajectory.solve_ballistic_arc(origin, 10.0f, target, targetVelocity, Gravity, out var s0, out var s1, out var time);

            Assert.AreEqual(2, numSolutions);
            Assert.IsTrue(s0.IsValid());
            Assert.IsTrue(s1.IsValid());
            Assert.IsTrue(time > 0);

            // the first solution meets the target at that time
            var projectile = origin + s0 * time + new Vector3(0, 0, -0.5f * Gravity * time * time);
            Assert.IsLessThan(0.001f, Vector3.Distance(projectile, target + targetVelocity * time));
        }

        /// <summary>
        /// A target straight above the shooter leaves no ground direction to aim along
        /// </summary>
        [TestMethod]
        public void Trajectory_StationaryTarget_StraightAbove()
        {
            var origin = new Vector3(10, 10, 0);
            var target = new Vector3(10, 10, 5);

            var numSolutions = Trajectory.solve_ballistic_arc(origin, 20.0f, target, Gravity, out var s0, out _, out _, out _);

            Assert.AreEqual(0, numSolutions);
            Assert.AreEqual(Vector3.Zero, s0);
        }
    }
}
