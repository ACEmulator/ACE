using System;
using System.Linq;
using System.Net;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Network;
using ACE.Server.Network.GameAction;
using ACE.Server.Tests.Physics.Library;

using AutonomousPosition = ACE.Networking.Common.Messages.GameActions.GameActionAutonomousPosition;
using AutonomousPositionHandler = ACE.Server.Network.GameAction.Actions.GameActionAutonomousPosition;
using Jump = ACE.Networking.Common.Messages.GameActions.GameActionJump;
using JumpHandler = ACE.Server.Network.GameAction.Actions.GameActionJump;
using MoveToState = ACE.Networking.Common.Messages.GameActions.GameActionMoveToState;
using MoveToStateHandler = ACE.Server.Network.GameAction.Actions.GameActionMoveToState;

namespace ACE.Server.Tests.Network
{
    [TestClass]
    public class MovementValidationTests
    {
        private const uint Cell = 0xA9B40019;

        private static readonly Vector3 origin = new Vector3(84.0f, 7.1f, 94.0f);
        private static readonly Vector3 velocity = new Vector3(0.0f, 18.0f, 20.9f);

        private static readonly float[] notFinite = { float.NaN, float.PositiveInfinity, float.NegativeInfinity };

        [TestMethod]
        public void WhatAClientSends_IsValid()
        {
            var state = new RawMotionState
            {
                CurrentHoldKey = HoldKey.Run,
                ForwardCommand = MotionCommand.WalkForward,
                TurnCommand = MotionCommand.TurnRight,
                TurnSpeed = -1.5f,
                Commands = new[] { new MotionItem(MotionCommand.Wave, 1, true, 1.0f) }
            };

            Assert.IsTrue(MovementValidation.IsValid(Move(state)));
            Assert.IsTrue(MovementValidation.IsValid(Move(new RawMotionState { Commands = Array.Empty<MotionItem>() })));
            Assert.IsTrue(MovementValidation.IsValid(Report(At(Cell, origin, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 2.0f)))));
            Assert.IsTrue(MovementValidation.IsValid(JumpOf(1.0f, velocity)));
        }

        [TestMethod]
        [DataRow(0xA9B40001u, true)]
        [DataRow(0xA9B40040u, true)]
        [DataRow(0x00000001u, true)]
        [DataRow(0xFEFE0040u, true)]
        [DataRow(0xA9B40000u, false)]
        [DataRow(0xA9B40041u, false)]
        [DataRow(0xA9B400FFu, false)]
        [DataRow(0xA9B4FFFEu, false)]
        [DataRow(0xA9B4FFFFu, false)]
        [DataRow(0xFFB40001u, false)]
        [DataRow(0xA9FF0001u, false)]
        [DataRow(0xFFFFFFFFu, false)]
        public void ACell_IsOneOfTheMap(uint cell, bool valid)
        {
            Assert.AreEqual(valid, MovementValidation.IsValid(At(cell, origin, Quaternion.Identity)));
        }

        [TestMethod]
        public void ARoom_IsOneOfTheDat()
        {
            DatFiles.Require();

            foreach (var sample in Worlds.Samples().Where(s => s.Cells > 0))
            {
                var firstRoom = (sample.Id & 0xFFFF0000) | 0x100;

                Assert.IsTrue(MovementValidation.IsValid(At(firstRoom, origin, Quaternion.Identity)));
                Assert.IsTrue(MovementValidation.IsValid(At(firstRoom + (uint)sample.Cells - 1, origin, Quaternion.Identity)));
                Assert.IsFalse(MovementValidation.IsValid(At(firstRoom | 0xFFFD, origin, Quaternion.Identity)));
            }
        }

        /// <summary>
        /// So the check of a land cell need not ask the dat.
        /// </summary>
        [TestMethod]
        public void EveryLandblockOfTheMap_IsInTheDat()
        {
            DatFiles.Require();

            for (var x = 0u; x < 0xFF; x++)
            {
                for (var y = 0u; y < 0xFF; y++)
                    Assert.IsTrue(DatManager.CellDat.AllFiles.ContainsKey(x << 24 | y << 16 | 0xFFFF));
            }
        }

        [TestMethod]
        public void ANumberThatIsNotFinite_IsNotValid()
        {
            foreach (var number in notFinite)
            {
                for (var i = 0; i < 3; i++)
                {
                    var point = origin;
                    point[i] = number;

                    var speed = velocity;
                    speed[i] = number;

                    Assert.IsFalse(MovementValidation.IsValid(At(Cell, point, Quaternion.Identity)));
                    Assert.IsFalse(MovementValidation.IsValid(JumpOf(1.0f, speed)));
                }

                for (var i = 0; i < 4; i++)
                {
                    var rotation = Quaternion.Identity;
                    rotation[i] = number;

                    Assert.IsFalse(MovementValidation.IsValid(At(Cell, origin, rotation)));
                }

                AssertSpeed(number, false);
                Assert.IsFalse(MovementValidation.IsValid(JumpOf(number, velocity)));
            }
        }

        [TestMethod]
        public void ARotation_IsUprightAndOfLengthOne()
        {
            Assert.IsFalse(MovementValidation.IsValid(At(Cell, origin, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.5f))));
            Assert.IsFalse(MovementValidation.IsValid(At(Cell, origin, Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.5f))));
            Assert.IsFalse(MovementValidation.IsValid(At(Cell, origin, default)));
            Assert.IsFalse(MovementValidation.IsValid(At(Cell, origin, new Quaternion(0, 0, 0, 2))));
        }

        [TestMethod]
        public void SpeedsAndActions_HaveALimit()
        {
            AssertSpeed(0.0f, true);
            AssertSpeed(MovementValidation.MaxSpeed, true);
            AssertSpeed(-MovementValidation.MaxSpeed, true);
            AssertSpeed(MovementValidation.MaxSpeed + 0.1f, false);
            AssertSpeed(-1e30f, false);

            Assert.IsTrue(MovementValidation.IsValid(Move(new RawMotionState { Commands = new MotionItem[MovementValidation.MaxActions] })));
            Assert.IsFalse(MovementValidation.IsValid(Move(new RawMotionState { Commands = new MotionItem[MovementValidation.MaxActions + 1] })));

            Assert.IsFalse(MovementValidation.IsValid(JumpOf(1.0f, new Vector3(0, 0, 50.1f))));
            Assert.IsFalse(MovementValidation.IsValid(JumpOf(1.0f, new Vector3(0, 0, float.MaxValue))));
        }

        /// <summary>
        /// The session has no player, so a handler that did anything with the message would throw.
        /// </summary>
        [TestMethod]
        public void AHandlerDropsWhatIsNotValid()
        {
            var session = new Session(new IPEndPoint(IPAddress.Loopback, 9000));
            var nowhere = At(0xA9B4FFFF, origin, Quaternion.Identity);

            MoveToStateHandler.Handle(session, new MoveToState(new RawMotionState { Commands = Array.Empty<MotionItem>() }, nowhere, 0, 0, 0, 0, true, false));
            AutonomousPositionHandler.Handle(session, Report(nowhere));
            JumpHandler.Handle(session, JumpOf(float.NaN, velocity));

            Assert.ThrowsExactly<NullReferenceException>(() => AutonomousPositionHandler.Handle(session, Report(At(Cell, origin, Quaternion.Identity))));
        }

        private static void AssertSpeed(float speed, bool valid)
        {
            Assert.AreEqual(valid, MovementValidation.IsValid(Move(new RawMotionState { ForwardSpeed = speed, Commands = Array.Empty<MotionItem>() })));
            Assert.AreEqual(valid, MovementValidation.IsValid(Move(new RawMotionState { SidestepSpeed = speed, Commands = Array.Empty<MotionItem>() })));
            Assert.AreEqual(valid, MovementValidation.IsValid(Move(new RawMotionState { TurnSpeed = speed, Commands = Array.Empty<MotionItem>() })));
        }

        private static WorldPosition At(uint cell, Vector3 origin, Quaternion rotation) => new WorldPosition(cell, origin, rotation);

        private static MoveToState Move(RawMotionState state) => new MoveToState(state, At(Cell, origin, Quaternion.Identity), 0, 0, 0, 0, true, false);

        private static AutonomousPosition Report(WorldPosition position) => new AutonomousPosition(position, 0, 0, 0, 0, true);

        private static Jump JumpOf(float extent, Vector3 velocity) => new Jump(extent, velocity, At(Cell, origin, Quaternion.Identity), 0, 0, 0, 0);
    }
}
