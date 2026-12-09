using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Physics;
using ACE.Server.Physics.Common;

namespace ACE.Server.Tests.Physics
{
    /// <summary>
    /// ObjectMaint.GetVisibleObjects from a dungeon cell and GetVisibleObjectsValuesExcept work with a list and sets that each thread keeps.
    /// These compare what they return, over random cells and objects, with the LINQ expressions they replaced.
    /// </summary>
    [TestClass]
    public class ObjectMaintVisibleObjectsTests
    {
        private const uint FirstPlayer = 0x50000001;
        private const uint FirstOther = 0x80000001;

        private static PhysicsObj Make(uint id) => new PhysicsObj { ID = id, WeenieObj = WeenieObject.DummyObject };

        /// <summary>
        /// Returns how many objects the calls returned in all
        /// </summary>
        private static int CompareFromRandomDungeonCells(int seed, int trials)
        {
            var random = new Random(seed);
            var landblock = new Landblock();
            var returned = 0;

            for (var trial = 0; trial < trials; trial++)
            {
                // players and other objects, some of them dat objects
                var objects = new List<PhysicsObj>();

                for (var i = random.Next(0, 6); i > 0; i--)
                    objects.Add(Make(FirstPlayer + (uint)objects.Count));

                for (var i = random.Next(0, 40); i > 0; i--)
                    objects.Add(Make(FirstOther + (uint)objects.Count));

                foreach (var obj in objects)
                    obj.DatObject = random.Next(10) == 0;

                // the one that looks is one of them, or is in none of the cells
                var viewer = objects.Count > 0 && random.Next(4) != 0 ? objects[random.Next(objects.Count)] : Make(FirstOther + 1000);
                viewer.CurLandblock = landblock;

                // a cell that sees up to five others
                var cell = new EnvCell();
                var cells = new List<EnvCell> { cell };

                for (var i = random.Next(0, 6); i > 0; i--)
                {
                    var visibleCell = new EnvCell();

                    cell.VisibleCells.Add(0x01D90100 + (uint)cells.Count, visibleCell);
                    cells.Add(visibleCell);
                }

                // an object can be in several cells, and so in the list more than once
                foreach (var obj in objects)
                {
                    for (var i = random.Next(0, 4); i > 0; i--)
                        cells[random.Next(cells.Count)].ObjectList.Add(obj);
                }

                var all = cells.SelectMany(c => c.ObjectList).ToList();

                var expectedAll = all.Where(i => !i.DatObject && i.ID != viewer.ID).Distinct().ToList();
                var expectedPlayers = all.Where(i => i.IsPlayer).Where(i => !i.DatObject && i.ID != viewer.ID).Distinct().ToList();

                var actualAll = viewer.ObjMaint.GetVisibleObjects(cell);
                var actualPlayers = viewer.ObjMaint.GetVisibleObjects(cell, ObjectMaint.VisibleObjectType.Players);

                Assert.IsTrue(expectedPlayers.SequenceEqual(actualPlayers), $"seed {seed} trial {trial}, players: expected {expectedPlayers.Count}, actual {actualPlayers.Count}");

                // compared after the second call: a list that was returned is the caller's own
                Assert.AreNotSame(actualAll, actualPlayers);
                Assert.IsTrue(expectedAll.SequenceEqual(actualAll), $"seed {seed} trial {trial}: expected {expectedAll.Count}, actual {actualAll.Count}");

                returned += actualAll.Count + actualPlayers.Count;
            }

            return returned;
        }

        [TestMethod]
        public void GetVisibleObjects_FromADungeonCell_GivesWhatLinqGave()
        {
            var returned = CompareFromRandomDungeonCells(1, 2000);

            Assert.IsTrue(returned > 10000, $"the lists that were compared held {returned} objects");
        }

        [TestMethod]
        public void GetVisibleObjects_FromADungeonCell_OnSeveralThreadsAtOnce()
        {
            var returned = new int[8];

            Parallel.For(0, returned.Length, new ParallelOptions { MaxDegreeOfParallelism = returned.Length }, i => returned[i] = CompareFromRandomDungeonCells(100 + i, 1000));

            Assert.IsTrue(returned.All(r => r > 5000), "the lists that were compared held " + string.Join(", ", returned) + " objects");
        }

        [TestMethod]
        public void GetVisibleObjectsValuesExcept_GivesWhatExceptGave()
        {
            var random = new Random(1);
            var player = Make(FirstPlayer);
            var others = Enumerable.Range(0, 40).Select(i => Make(FirstOther + (uint)i)).ToList();
            var returned = 0;

            for (var step = 0; step < 5000; step++)
            {
                var other = others[random.Next(others.Count)];

                if (random.Next(3) != 0)
                    player.ObjMaint.AddVisibleObject(other);
                else
                    player.ObjMaint.RemoveVisibleObject(other, false);

                // what the player sees from its new cell: any of the objects in any order, and at times one of them twice
                var visible = others.Where(_ => random.Next(3) == 0).OrderBy(_ => random.Next()).ToList();

                if (visible.Count > 0 && random.Next(4) == 0)
                    visible.Add(visible[random.Next(visible.Count)]);

                var expected = player.ObjMaint.GetVisibleObjectsValues().Except(visible).ToList();
                var actual = player.ObjMaint.GetVisibleObjectsValuesExcept(visible);

                Assert.IsTrue(expected.SequenceEqual(actual), $"step {step}: expected {expected.Count}, actual {actual.Count}");

                returned += actual.Count;
            }

            Assert.IsTrue(returned > 10000, $"the lists that were compared held {returned} objects");
        }
    }
}
