using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Physics.Common;

using MotionState = global::ACE.Physics.Common.MotionState;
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
        /// In 090001A9, 090001FE, 0900020F and 09000230 two of these motions start one another again without end. Without the library's
        /// guard that is a stack overflow, which ends the test run, and a stop that never ends runs into the time limit.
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
                        var state = new MotionState();
                        var sequence = new Sequence(data);
                        uint animations = 0;

                        table.SetDefaultState(state, sequence, ref animations);
                        table.DoObjectMotion(style, state, sequence, 1.0f, out _);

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
