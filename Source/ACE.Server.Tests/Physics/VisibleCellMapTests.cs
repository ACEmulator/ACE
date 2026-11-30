using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Physics.Common;

namespace ACE.Server.Tests.Physics
{
    [TestClass]
    public class VisibleCellMapTests
    {
        [TestMethod]
        public void VisibleCellMap_AddOnly_MatchesDictionaryInOrder()
        {
            var random = new Random(1);

            for (var trial = 0; trial < 1000; trial++)
            {
                var map = new VisibleCellMap(random.Next(0, 8));
                var dictionary = new Dictionary<uint, EnvCell>();
                var count = random.Next(0, 150);

                for (var i = 0; i < count; i++)
                {
                    var key = (uint)random.Next(0, 300);
                    var cell = new EnvCell();

                    var dictionaryThrew = Throws(() => dictionary.Add(key, cell));
                    var mapThrew = Throws(() => map.Add(key, cell));

                    Assert.AreEqual(dictionaryThrew, mapThrew);
                }

                var expectedValues = dictionary.Values.ToList();
                var actualValues = map.Values.ToList();

                Assert.AreEqual(dictionary.Count, map.Count);
                Assert.AreEqual(expectedValues.Count, actualValues.Count);

                for (var i = 0; i < expectedValues.Count; i++)
                    Assert.AreSame(expectedValues[i], actualValues[i]);

                for (uint key = 0; key < 300; key++)
                {
                    Assert.AreEqual(dictionary.ContainsKey(key), map.ContainsKey(key));
                    Assert.AreEqual(dictionary.TryGetValue(key, out var expected), map.TryGetValue(key, out var actual));
                    Assert.AreSame(expected, actual);
                }
            }
        }

        [TestMethod]
        public void VisibleCellMap_AddRemove_MatchesDictionary()
        {
            var random = new Random(2);

            for (var trial = 0; trial < 1000; trial++)
            {
                var map = new VisibleCellMap();
                var dictionary = new Dictionary<uint, EnvCell>();
                var operations = random.Next(0, 200);

                for (var i = 0; i < operations; i++)
                {
                    var key = (uint)random.Next(0, 64);

                    if (random.Next(3) == 0)
                    {
                        Assert.AreEqual(dictionary.Remove(key), map.Remove(key));
                    }
                    else
                    {
                        var cell = new EnvCell();
                        Assert.AreEqual(Throws(() => dictionary.Add(key, cell)), Throws(() => map.Add(key, cell)));
                    }

                    Assert.AreEqual(dictionary.Count, map.Count);
                }

                var expectedSet = new HashSet<EnvCell>(dictionary.Values, ReferenceEqualityComparer.Instance);

                Assert.AreEqual(expectedSet.Count, map.Values.Count);
                Assert.IsTrue(expectedSet.SetEquals(map.Values));

                for (uint key = 0; key < 64; key++)
                {
                    Assert.AreEqual(dictionary.TryGetValue(key, out var expected), map.TryGetValue(key, out var actual));
                    Assert.AreSame(expected, actual);
                }
            }
        }

        [TestMethod]
        public void VisibleCellMap_AddDuplicateKey_Throws()
        {
            var map = new VisibleCellMap();
            map.Add(5, new EnvCell());

            Assert.ThrowsExactly<ArgumentException>(() => map.Add(5, new EnvCell()));
            Assert.AreEqual(1, map.Count);
        }

        private static bool Throws(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }
    }
}
