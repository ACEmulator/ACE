using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The land cells that the box of an object reaches into across the border of its landblock. A server's world keeps the object
    /// to its own landblock. A client's world enters it in the cells of the landblocks around that are held, as retail does.<para />
    /// There is nothing to compare with in a client's world. The code is written from the retail client, and these tests show that it
    /// does what that code is read to do: they cannot show that the reading is right.
    /// </summary>
    [TestClass]
    public class OutsideCellsTests
    {
        // how far past the border a human stands clear of the cells on the other side
        private const float Clear = 0.6f;

        /// <summary>
        /// Keeps the landblocks itself, as a client does, and loads the ones that are asked for.
        /// </summary>
        private sealed class Host
        {
            public readonly PhysicsWorld World;
            public readonly Dictionary<uint, Landblock> Landblocks = new Dictionary<uint, Landblock>();

            public Host(PhysicsRole role, bool tellsWhatItHolds = true)
            {
                World = new PhysicsWorld(DatFiles.Require(), role) { LandblockSource = Get };

                if (tellsWhatItHolds)
                    World.HeldLandblockSource = id => Landblocks.GetValueOrDefault(id);
            }

            public Landblock Get(uint id)
            {
                if (Landblocks.TryGetValue(id, out var landblock))
                    return landblock;

                if (!World.Data.CellDat.AllFiles.ContainsKey(id))
                    return null;

                landblock = World.CreateLandblock(id);

                Landblocks.Add(id, landblock);
                landblock.PostInit();

                return landblock;
            }

            public void Drop(uint id)
            {
                Landblocks[id].ReleaseShadowObjs();
                Landblocks.Remove(id);
            }
        }

        /// <summary>
        /// An object whose box reaches over one side of its landblock, and the part of the box on the other side.
        /// </summary>
        private readonly struct Overhang
        {
            public readonly uint Landblock;
            public readonly int Index;
            public readonly uint Neighbour;

            // in the space of the neighbour, from where a human stands clear of the border
            public readonly float MinX, MinY, MaxX, MaxY;

            public Overhang(uint landblock, int index, uint neighbour, float minX, float minY, float maxX, float maxY)
            {
                Landblock = landblock;
                Index = index;
                Neighbour = neighbour;
                MinX = minX;
                MinY = minY;
                MaxX = maxX;
                MaxY = maxY;
            }

            public PhysicsObj In(Landblock landblock)
            {
                return Statics(landblock).ElementAt(Index);
            }
        }

        private static readonly object Gate = new object();

        private static List<Overhang> overhangs;

        private uint nextId = 0x50000001;

        [TestMethod]
        public void InAClientsWorldABoxEntersTheCellsOfTheLandblockNextToIt()
        {
            var overhang = First();
            var host = new Host(PhysicsRole.Client);

            var neighbour = host.Get(overhang.Neighbour);
            var obj = overhang.In(host.Get(overhang.Landblock));

            var across = CellsIn(obj, overhang.Neighbour);

            Assert.IsNotEmpty(across, "the object is in no cell of the landblock its box reaches into");

            foreach (var shadow in obj.ShadowObjects.Where(s => s.Cell.Id >> 16 == overhang.Neighbour >> 16))
            {
                Assert.AreSame(neighbour.GetLandCell(shadow.Cell.Id), shadow.Cell);
                Assert.Contains(shadow, shadow.Cell.ShadowObjectList, "the cell does not know the object");
            }
        }

        [TestMethod]
        public void ALandblockThatArrivesLaterIsEnteredToo()
        {
            var overhang = First();

            var first = new Host(PhysicsRole.Client);

            first.Get(overhang.Neighbour);

            var expected = CellsIn(overhang.In(first.Get(overhang.Landblock)), overhang.Neighbour);

            var host = new Host(PhysicsRole.Client);
            var obj = overhang.In(host.Get(overhang.Landblock));

            Assert.IsFalse(host.Landblocks.ContainsKey(overhang.Neighbour), "the landblock next to it was loaded for the object");
            Assert.IsEmpty(CellsIn(obj, overhang.Neighbour));
            Assert.IsTrue(obj.HasMissingCells, "the object does not know that a cell was missing");

            host.Get(overhang.Neighbour);

            CollectionAssert.AreEqual(expected, CellsIn(obj, overhang.Neighbour), "the order in which the landblocks arrive changed the cells");
        }

        [TestMethod]
        public void ALandblockThatIsDroppedIsForgottenAndTheOneThatComesBackIsEntered()
        {
            var overhang = First();
            var host = new Host(PhysicsRole.Client);

            host.Get(overhang.Neighbour);

            var obj = overhang.In(host.Get(overhang.Landblock));
            var expected = CellsIn(obj, overhang.Neighbour);

            host.Drop(overhang.Neighbour);

            Assert.IsEmpty(CellsIn(obj, overhang.Neighbour), "the object kept a cell of a landblock that is gone");
            Assert.IsTrue(obj.HasMissingCells);

            var back = host.Get(overhang.Neighbour);

            CollectionAssert.AreEqual(expected, CellsIn(obj, overhang.Neighbour));

            foreach (var shadow in obj.ShadowObjects.Where(s => s.Cell.Id >> 16 == overhang.Neighbour >> 16))
                Assert.AreSame(back.GetLandCell(shadow.Cell.Id), shadow.Cell, "the object is in a cell of the landblock that was dropped");
        }

        [TestMethod]
        public void ALandblockThatIsDroppedTakesItsObjectsOutOfTheCellsAround()
        {
            var overhang = First();
            var host = new Host(PhysicsRole.Client);

            var neighbour = host.Get(overhang.Neighbour);

            var alone = Entries(neighbour);

            host.Get(overhang.Landblock);

            var before = Entries(neighbour);

            Assert.IsGreaterThan(alone, before);

            host.Drop(overhang.Landblock);

            Assert.AreEqual(alone, Entries(neighbour), "an object of the landblock that is gone is still in a cell");

            host.Get(overhang.Landblock);

            Assert.AreEqual(before, Entries(neighbour), "the landblock that came back entered its objects a second time");
        }

        // a cylinder of a static object of the first crosses the border to the second: that enters the cells on the other side in both roles
        private const uint Reaching = 0x8E51FFFF;
        private const uint Reached = 0x8D51FFFF;

        [TestMethod]
        public void InAServersWorldTooALandblockThatIsDroppedTakesItsObjectsOutOfTheCellsAround()
        {
            var host = new Host(PhysicsRole.Server, false);
            var neighbour = host.Get(Reached);

            var alone = Entries(neighbour);

            host.Get(Reaching);

            var before = Entries(neighbour);

            Assert.IsGreaterThan(alone, before);

            host.Drop(Reaching);

            Assert.AreEqual(alone, Entries(neighbour), "an object of the landblock that is gone is still in a cell");

            host.Get(Reaching);

            Assert.AreEqual(before, Entries(neighbour), "the landblock that came back entered its objects a second time");
        }

        [TestMethod]
        [DataRow(PhysicsRole.Server)]
        [DataRow(PhysicsRole.Client)]
        public void AWorldThatDropsItsOwnLandblockTakesItsObjectsOutOfTheCellsAround(PhysicsRole role)
        {
            var world = new PhysicsWorld(DatFiles.Require(), role);
            var neighbour = world.GetLandblock(Reached);

            var alone = Entries(neighbour);

            world.GetLandblock(Reaching);

            Assert.IsGreaterThan(alone, Entries(neighbour));
            Assert.IsTrue(world.UnloadLandblock(Reaching));
            Assert.AreEqual(alone, Entries(neighbour));
            Assert.IsNull(world.FindLandblock(Reaching));
            Assert.IsFalse(world.UnloadLandblock(Reaching));
        }

        [TestMethod]
        [DataRow(PhysicsRole.Server)]
        [DataRow(PhysicsRole.Client)]
        public void NothingOfALandblockThatIsDroppedIsInTheWorld(PhysicsRole role)
        {
            // a town: buildings, rooms with objects in them, objects outdoors
            const uint town = 0xA9B4FFFF;

            var host = new Host(role);
            var landblock = host.Get(town);

            for (var cell = 0x100u; cell < 0x100 + landblock.Info.NumCells; cell++)
                host.World.GetLandCell((town & 0xFFFF0000) | cell);

            var cells = landblock.LandCells.Concat<ObjCell>(landblock.GetEnvCells()).ToList();
            var rooms = cells.OfType<EnvCell>().ToList();
            var objects = Statics(landblock).Concat(rooms.SelectMany(cell => cell.StaticObjects)).Concat(landblock.Buildings).ToList();

            Assert.IsNotEmpty(landblock.Buildings);
            Assert.IsNotEmpty(landblock.StaticObjects);
            Assert.IsTrue(rooms.Any(cell => cell.StaticObjects.Count > 0));

            host.Drop(town);

            Assert.IsTrue(objects.All(obj => obj.CurCell == null && obj.Position.Cell == 0 && obj.ShadowObjects.Count == 0), "an object did not leave the world");
            Assert.IsTrue(cells.All(cell => cell.ObjectList.Count == 0 && cell.ShadowObjectList.Count == 0), "a cell still has an object");
            Assert.IsTrue(landblock.LandCells.All(cell => cell.Building == null), "a cell still has its building");
        }

        [TestMethod]
        public void ALandblockThatIsDroppedAndHeldDoesNotHoldItsNeighbours()
        {
            var host = new Host(PhysicsRole.Server, false);

            var (held, neighbour) = LoadAndDropBoth(host);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Assert.IsFalse(neighbour.IsAlive);

            GC.KeepAlive(held);
            GC.KeepAlive(host);
        }

        // the first is dropped while the second is its neighbour and has an object in its cells, then the second
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static (Landblock Held, WeakReference Neighbour) LoadAndDropBoth(Host host)
        {
            var held = host.Get(Reached);
            var neighbour = host.Get(Reaching);

            held.SetAdjacents(new[] { neighbour });
            neighbour.SetAdjacents(new[] { held });

            host.Drop(Reached);
            neighbour.SetAdjacents(Array.Empty<Landblock>());

            host.Drop(Reaching);

            return (held, new WeakReference(neighbour));
        }

        [TestMethod]
        public void ALandblockThatIsDroppedIsNotHeldOnTo()
        {
            var overhang = First();

            // the landblock the object stands in is dropped, then the one it reaches into
            foreach (var (kept, dropped) in new[] { (overhang.Neighbour, overhang.Landblock), (overhang.Landblock, overhang.Neighbour) })
            {
                var host = new Host(PhysicsRole.Client);

                host.Get(kept);

                var gone = LoadAndDrop(host, dropped);

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();

                Assert.IsFalse(gone.IsAlive, $"something of landblock {kept:X8}, which stayed, still points at {dropped:X8}, which was dropped");

                GC.KeepAlive(host);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference LoadAndDrop(Host host, uint landblockId)
        {
            var landblock = new WeakReference(host.Get(landblockId));

            host.Drop(landblockId);

            return landblock;
        }

        [TestMethod]
        public void AServersWorldKeepsABoxToItsOwnLandblock()
        {
            var overhang = First();
            var host = new Host(PhysicsRole.Server);

            host.Get(overhang.Neighbour);

            var obj = overhang.In(host.Get(overhang.Landblock));

            Assert.IsEmpty(CellsIn(obj, overhang.Neighbour));
        }

        [TestMethod]
        public void AHostThatDoesNotTellWhatItHoldsKeepsABoxToItsOwnLandblock()
        {
            var overhang = First();
            var host = new Host(PhysicsRole.Client, false);

            host.Get(overhang.Neighbour);

            var obj = overhang.In(host.Get(overhang.Landblock));

            Assert.IsEmpty(CellsIn(obj, overhang.Neighbour));
        }

        [TestMethod]
        public void NoLandblockIsLoadedForABox()
        {
            // a box that asked for its cells the usual way pulled in one landblock after the other: 1,455 for one of these
            foreach (var sample in Worlds.Samples())
            {
                var client = new Host(PhysicsRole.Client);
                var server = new Host(PhysicsRole.Server);

                client.Get(sample.Id);
                server.Get(sample.Id);

                CollectionAssert.AreEquivalent(server.Landblocks.Keys, client.Landblocks.Keys, $"landblock {sample.Id:X8}");
            }
        }

        [TestMethod]
        public void AHumanCannotStandInThePartOfAnObjectThatReachesOverTheBorder()
        {
            var stopped = false;

            foreach (var overhang in All())
            {
                // without the cells of the landblock next to it, the object is not found from there
                var free = Stands(new Host(PhysicsRole.Client, false), overhang);
                var entered = Stands(new Host(PhysicsRole.Client), overhang);

                for (var i = 0; i < free.Count; i++)
                {
                    if (free[i] && !entered[i])
                        stopped = true;

                    Assert.IsFalse(entered[i] && !free[i], $"landblock {overhang.Landblock:X8}, object {overhang.Index}: a human stands where it could not before");
                }

                if (stopped)
                    return;
            }

            Assert.Inconclusive("none of the objects in the sampled landblocks stops a human past the border");
        }

        // whether a human can be put at each of the places of a grid over the part of the box past the border
        private List<bool> Stands(Host host, Overhang overhang)
        {
            var neighbour = host.Get(overhang.Neighbour);

            host.Get(overhang.Landblock);

            var stands = new List<bool>();
            var step = Math.Max(0.75f, MathF.Sqrt((overhang.MaxX - overhang.MinX) * (overhang.MaxY - overhang.MinY) / 150.0f));

            for (var x = overhang.MinX; x <= overhang.MaxX; x += step)
            {
                for (var y = overhang.MinY; y <= overhang.MaxY; y += step)
                {
                    var point = new Vector3(x, y, 0);

                    point.Z = neighbour.GetZ(point) + 0.05f;

                    var human = new PhysicsObj(host.World);

                    human.MakeAnimObject(ClientRig.Human, true);
                    human.SetObjectId(nextId++);
                    human.SetMotionTableId(ClientRig.HumanMotionTable);
                    human.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;

                    var cellId = LandDefs.GetOutdoorCell(overhang.Neighbour, point);

                    human.Position.Cell = cellId;

                    var entered = human.EnterWorld(new WorldPosition(cellId, new WorldFrame(point, Quaternion.Identity))) && human.CurCell != null;

                    // it stands when it is where it was put: an object in the way pushes it aside or leaves it no place
                    var at = human.Position.Frame.Origin;

                    stands.Add(entered && human.Position.Cell >> 16 == overhang.Neighbour >> 16 && new Vector2(at.X - point.X, at.Y - point.Y).Length() <= 0.1f);

                    human.DestroyObject();
                }
            }

            return stands;
        }

        // the entries in the cells of a landblock that belong to objects standing in another
        private static int Entries(Landblock inCellsOf)
        {
            return inCellsOf.LandCells.Sum(cell => cell.ShadowObjectList.Count);
        }

        private static List<uint> CellsIn(PhysicsObj obj, uint landblockId)
        {
            return obj.ShadowObjects.Select(shadow => shadow.Cell.Id).Where(id => id >> 16 == landblockId >> 16).OrderBy(id => id).ToList();
        }

        private static IEnumerable<PhysicsObj> Statics(Landblock landblock)
        {
            return landblock.StaticObjects.Concat(landblock.Scenery);
        }

        private static Overhang First()
        {
            return All()[0];
        }

        /// <summary>
        /// The outdoor objects with a physics tree in the sampled landblocks whose boxes reach more than a metre over one side,
        /// where loading the landblock does not load the one on that side.
        /// </summary>
        private static List<Overhang> All()
        {
            lock (Gate)
            {
                if (overhangs != null)
                    return overhangs;

                var found = new List<Overhang>();

                foreach (var sample in Worlds.Samples())
                {
                    var host = new Host(PhysicsRole.Server);
                    var landblock = host.Get(sample.Id);

                    if (landblock == null)
                        continue;

                    var origin = new WorldPosition((sample.Id & 0xFFFF0000) | 1, WorldFrame.Identity);
                    var index = -1;

                    foreach (var obj in Statics(landblock))
                    {
                        index++;

                        if (obj.PartArray == null || (obj.State & PhysicsState.HasPhysicsBSP) == 0 || obj.CurCell == null || (obj.CurCell.Id & 0xFFFF) >= 0x100)
                            continue;

                        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;

                        foreach (var part in obj.PartArray.Parts)
                        {
                            if (part == null)
                                continue;

                            var box = new BBox();

                            box.LocalToGlobal(part.GetBoundingBox(), part.Pos, origin);

                            minX = Math.Min(minX, box.Min.X);
                            minY = Math.Min(minY, box.Min.Y);
                            maxX = Math.Max(maxX, box.Max.X);
                            maxY = Math.Max(maxY, box.Max.Y);
                        }

                        var over = new[] { -minX, -minY, maxX - 192.0f, maxY - 192.0f };
                        var most = over.Max();

                        if (most <= 1.0f)
                            continue;

                        var blockX = (int)(sample.Id >> 24);
                        var blockY = (int)((sample.Id >> 16) & 0xFF);

                        // the part past the border, in the space of the landblock on that side
                        switch (Array.IndexOf(over, most))
                        {
                            case 0:
                                blockX--;
                                minX = 192.0f - most;
                                maxX = 192.0f - Clear;
                                break;

                            case 1:
                                blockY--;
                                minY = 192.0f - most;
                                maxY = 192.0f - Clear;
                                break;

                            case 2:
                                blockX++;
                                minX = Clear;
                                maxX = most;
                                break;

                            default:
                                blockY++;
                                minY = Clear;
                                maxY = most;
                                break;
                        }

                        if (blockX < 0 || blockY < 0 || blockX > 0xFE || blockY > 0xFE)
                            continue;

                        var neighbour = ((uint)blockX << 24) | ((uint)blockY << 16) | 0xFFFF;

                        if (host.Landblocks.ContainsKey(neighbour) || !host.World.Data.CellDat.AllFiles.ContainsKey(neighbour))
                            continue;

                        found.Add(new Overhang(sample.Id, index, neighbour, Math.Max(minX, Clear), Math.Max(minY, Clear), Math.Min(maxX, 192.0f - Clear), Math.Min(maxY, 192.0f - Clear)));
                    }
                }

                if (found.Count == 0)
                    Assert.Inconclusive("none of the sampled landblocks has an object whose box reaches over its border");

                return overhangs = found;
            }
        }
    }
}
