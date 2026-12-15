using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader.FileTypes;
using ACE.Physics.Common;

using OldLandblock = global::ACE.Server.Physics.Common.Landblock;
using OldLScape = global::ACE.Server.Physics.Common.LScape;
using OldPhysicsObj = global::ACE.Server.Physics.PhysicsObj;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The two worlds that the tests of the landscape and of moving objects compare: ACE.Server's, which is global, and one of the library.
    /// Both are filled from the same dat files, and stay as the tests leave them: a test puts its objects in landblocks of its own.
    /// </summary>
    internal static class Worlds
    {
        private static readonly object Gate = new object();

        private static PhysicsWorld world;
        private static PhysicsWorld clientWorld;
        private static List<LandblockSample> samples;

        /// <summary>
        /// The library's world, which loads the landblocks that are asked for, grows scenery, and moves parts as the server does.
        /// </summary>
        public static PhysicsWorld Require()
        {
            var data = DatFiles.Require();

            lock (Gate)
                return world ??= new PhysicsWorld(data);
        }

        /// <summary>
        /// A world as a client has it: no server to compare with, shared by the tests of the client's role.
        /// </summary>
        public static PhysicsWorld RequireClient()
        {
            var data = DatFiles.Require();

            lock (Gate)
                return clientWorld ??= new PhysicsWorld(data, PhysicsRole.Client);
        }

        /// <summary>
        /// The server's landblock of an id, initialised as the server initialises it.
        /// The server's own landblock starts to load its objects from a database in the background, which fails here and is not waited for.
        /// </summary>
        public static OldLandblock OldLandblock(uint landblockId)
        {
            return OldLScape.get_landblock(landblockId | 0xFFFF);
        }

        /// <summary>
        /// The landblocks the tests look at: the ones with the most buildings, the most indoor cells and the most placed objects, and a spread of the rest.
        /// </summary>
        public static List<LandblockSample> Samples()
        {
            var data = DatFiles.Require();

            lock (Gate)
            {
                if (samples != null)
                    return samples;

                var all = new List<LandblockSample>();

                foreach (var id in data.CellDat.AllFiles.Keys.Where(k => (k & 0xFFFF) == 0xFFFE).OrderBy(k => k))
                {
                    var info = data.CellDat.ReadFromDat<LandblockInfo>(id);

                    all.Add(new LandblockSample(id | 0xFFFF, info.Buildings.Count, (int)info.NumCells, info.Objects.Count));
                }

                var chosen = new Dictionary<uint, LandblockSample>();

                foreach (var sample in all.OrderByDescending(s => s.Buildings).Take(20))
                    chosen[sample.Id] = sample;

                foreach (var sample in all.Where(s => s.Buildings == 0).OrderByDescending(s => s.Cells).Take(12))
                    chosen[sample.Id] = sample;

                foreach (var sample in all.OrderByDescending(s => s.Objects).Take(12))
                    chosen[sample.Id] = sample;

                var known = all.ToDictionary(s => s.Id);
                var index = 0;

                foreach (var id in data.CellDat.AllFiles.Keys.Where(k => (k & 0xFFFF) == 0xFFFF).OrderBy(k => k))
                {
                    if (index++ % 331 != 0)
                        continue;

                    chosen.TryAdd(id, known.TryGetValue(id, out var sample) ? sample : new LandblockSample(id, 0, 0, 0));
                }

                samples = chosen.Values.OrderBy(s => s.Id).ToList();

                Assert.IsGreaterThan(100, samples.Count);

                return samples;
            }
        }

        public static string Describe(OldPhysicsObj obj)
        {
            return $"{obj.ID:X8} data {(obj.PartArray == null ? 0 : obj.PartArray.GetDataID()):X8} at {obj.Position.ObjCellID:X8} {obj.Position.Frame.Origin}";
        }

        public static string Describe(PhysicsObj obj)
        {
            return $"{obj.Id:X8} data {obj.GetDataId():X8} at {obj.Position.Cell:X8} {obj.Position.Frame.Origin}";
        }
    }

    internal sealed class LandblockSample
    {
        public readonly uint Id;
        public readonly int Buildings;
        public readonly int Cells;
        public readonly int Objects;

        public LandblockSample(uint id, int buildings, int cells, int objects)
        {
            Id = id;
            Buildings = buildings;
            Cells = cells;
            Objects = objects;
        }
    }
}
