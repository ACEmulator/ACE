using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Physics.Common;

using MotionState = global::ACE.Physics.Common.MotionState;
using MotionTable = global::ACE.Physics.Common.MotionTable;
using Sequence = global::ACE.Physics.Common.Sequence;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The motion tables of the portal dat with the turns and sidesteps that a client can be told of at once.
    /// ACE.Server's physics is not asked: on four tables it does not return (see WouldNotReturn in <see cref="AnimationTests"/>).
    /// </summary>
    [TestClass]
    public class MotionTableTests
    {
        private static readonly MotionCommand[] TurnsAndSidesteps =
        {
            MotionCommand.TurnRight, MotionCommand.TurnLeft, MotionCommand.SideStepRight, MotionCommand.SideStepLeft,
        };

        /// <summary>
        /// The tables in which two of these motions start one another again without end, with the two.
        /// </summary>
        private static readonly (uint Table, MotionCommand First, MotionCommand Second)[] EndlessPairs =
        {
            (0x090001A9, MotionCommand.TurnRight, MotionCommand.SideStepRight),
            (0x090001FE, MotionCommand.TurnRight, MotionCommand.TurnLeft),
            (0x0900020F, MotionCommand.TurnRight, MotionCommand.SideStepRight),
            (0x09000230, MotionCommand.TurnRight, MotionCommand.SideStepRight),
        };

        /// <summary>
        /// Without the library's guard an endless pair is a stack overflow, which ends the test run, and a stop that never ends runs
        /// into the time limit.
        /// </summary>
        [TestMethod]
        [Timeout(120_000, CooperativeCancellation = false)]
        public void EveryTable_TakesTurnsAndSidestepsTogether_AndStops()
        {
            var data = DatFiles.Require();
            var tables = data.PortalDat.AllFiles.Keys.Where(id => id >> 24 == 0x09).Order().ToList();
            var stopped = 0;

            foreach (var id in tables)
            {
                var table = data.GetMotionTable(id);

                foreach (var style in table.StyleDefaults.Keys)
                {
                    foreach (var motions in Orders())
                    {
                        var state = NewState(data, table, style, out var sequence);

                        foreach (var motion in motions)
                            table.DoObjectMotion((uint)motion, state, sequence, 1.0f, out _);

                        table.StopObjectCompletely(state, sequence, out _);
                        Assert.AreEqual(0, state.Modifiers.Count, $"{id:X8}, style {style:X8}, {string.Join(", ", motions)}");
                        stopped++;
                    }
                }
            }

            Assert.IsTrue(stopped > 0);
            Console.WriteLine($"{tables.Count} tables, {stopped} times");
        }

        /// <summary>
        /// A state that was in an endless pair and was stopped starts its modifiers again like one that never was: a turn or a
        /// sidestep that is in play when the object begins to walk or run still turns or moves it.
        /// </summary>
        [TestMethod]
        public void AStateThatWasInAnEndlessPair_StartsItsModifiersAgain()
        {
            var data = DatFiles.Require();
            var turned = 0;

            foreach (var pair in EndlessPairs)
            {
                var table = data.GetMotionTable(pair.Table);

                foreach (var style in table.StyleDefaults.Keys)
                {
                    foreach (var modifier in TurnsAndSidesteps.Where(motion => motion != pair.First && motion != pair.Second))
                    {
                        foreach (var substate in new[] { MotionCommand.WalkForward, MotionCommand.RunForward })
                        {
                            var used = NewState(data, table, style, out var usedSequence);

                            table.DoObjectMotion((uint)pair.First, used, usedSequence, 1.0f, out _);
                            table.DoObjectMotion((uint)pair.Second, used, usedSequence, 1.0f, out _);
                            table.StopObjectCompletely(used, usedSequence, out _);

                            var fresh = NewState(data, table, style, out var freshSequence);

                            foreach (var motion in new[] { modifier, substate })
                            {
                                table.DoObjectMotion((uint)motion, used, usedSequence, 1.0f, out _);
                                table.DoObjectMotion((uint)motion, fresh, freshSequence, 1.0f, out _);
                            }

                            var what = $"{pair.Table:X8}, style {style:X8}, {modifier} then {substate}";

                            Assert.AreEqual(fresh.Substate, used.Substate, what);
                            CollectionAssert.AreEqual(fresh.Modifiers.Select(m => m.Id).ToList(), used.Modifiers.Select(m => m.Id).ToList(), what);
                            Assert.AreEqual(freshSequence.Velocity, usedSequence.Velocity, what);
                            Assert.AreEqual(freshSequence.Omega, usedSequence.Omega, what);

                            if (fresh.Modifiers.Count > 0 && (freshSequence.Velocity.X != 0.0f || freshSequence.Omega.Z != 0.0f))
                                turned++;
                        }
                    }
                }
            }

            // otherwise nothing was started again that would show
            Assert.IsTrue(turned > 0);
            Console.WriteLine($"{turned} times with a modifier that turns or moves the object");
        }

        /// <summary>
        /// A state in a style of a table, as an object has it that was just made.
        /// </summary>
        private static MotionState NewState(PhysicsData data, MotionTable table, uint style, out Sequence sequence)
        {
            var state = new MotionState();
            sequence = new Sequence(data);
            uint animations = 0;

            table.SetDefaultState(state, sequence, ref animations);
            table.DoObjectMotion(style, state, sequence, 1.0f, out _);

            return state;
        }

        /// <summary>
        /// The motions in every order of two and of three.
        /// </summary>
        private static IEnumerable<MotionCommand[]> Orders()
        {
            foreach (var first in TurnsAndSidesteps)
            {
                foreach (var second in TurnsAndSidesteps.Where(motion => motion != first))
                {
                    yield return new[] { first, second };

                    foreach (var third in TurnsAndSidesteps.Where(motion => motion != first && motion != second))
                        yield return new[] { first, second, third };
                }
            }
        }
    }
}
