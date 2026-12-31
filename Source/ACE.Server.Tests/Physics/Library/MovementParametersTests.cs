using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Physics.Common;

using MovementParameters = global::ACE.Physics.Common.MovementParameters;

namespace ACE.Server.Tests.Physics.Library
{
    [TestClass]
    public class MovementParametersTests
    {
        private const MovementParams Gaits = MovementParams.CanWalk | MovementParams.CanRun | MovementParams.CanCharge;

        /// <summary>
        /// retail: MovementParameters::MovementParameters, where the flags are 0x1EE0F
        /// </summary>
        [TestMethod]
        public void TheDefaultsAreRetails()
        {
            var movementParams = new MovementParameters();

            Assert.AreEqual((MovementParams)0x1EE0F, movementParams.Flags);
            Assert.AreEqual(15.0f, movementParams.WalkRunThreshold);
            Assert.AreEqual(0.6f, movementParams.DistanceToObject);
        }

        /// <summary>
        /// retail: MovementParameters::get_command
        /// </summary>
        [TestMethod]
        [DataRow(MovementParams.CanWalk | MovementParams.CanRun, 15.5f, HoldKey.None)]
        [DataRow(MovementParams.CanWalk | MovementParams.CanRun, 15.7f, HoldKey.Run)]
        [DataRow(MovementParams.CanWalk, 100.0f, HoldKey.None)]
        [DataRow(MovementParams.CanRun, 1.0f, HoldKey.Run)]    // ACE.Server's monsters
        [DataRow(MovementParams.CanCharge, 1.0f, HoldKey.Run)]    // retail's
        [DataRow(Gaits, 1.0f, HoldKey.Run)]
        public void AMoveRunsToItsEndOnlyWhenItMayNotWalkOrCharges(MovementParams gaits, float distance, HoldKey expected)
        {
            var movementParams = new MovementParameters();

            movementParams.Flags = (movementParams.Flags & ~Gaits) | gaits;

            uint motion = 0;
            var holdKey = HoldKey.Invalid;
            var movingAway = false;

            movementParams.GetCommand(distance, 0.0f, ref motion, ref holdKey, ref movingAway);

            Assert.AreEqual((uint)MotionCommand.WalkForward, motion);
            Assert.AreEqual(expected, holdKey);
        }

        [TestMethod]
        public void CopySomeTakesTheChargeOver()
        {
            var some = new MovementParameters();

            some.CopySome(new MovementParameters { CanCharge = true });
            Assert.IsTrue(some.CanCharge);

            some.CopySome(new MovementParameters());
            Assert.IsFalse(some.CanCharge);
        }
    }
}
