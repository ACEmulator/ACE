using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library under several threads, as a server uses it: one world, its landblocks updated side by side, and the tables of who sees
    /// whom told and asked from every thread. There is no server to compare with here: the library is compared with itself on one thread.
    /// </summary>
    [TestClass]
    public class ThreadTests
    {
        private const double Tick = 1.0 / 30.0;

        // setups that collide as spheres or cylinders and have no script, motion table or animation of their own
        private static readonly uint[] Setups = { 0x02000001, 0x02000003, 0x02000004, 0x02000006, 0x02000031, 0x02000034, 0x02000037, 0x02000038, 0x02000039 };

        private static readonly PhysicsState[] States =
        {
            PhysicsState.Gravity | PhysicsState.ReportCollisions,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide,
            PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.Inelastic,
        };

        private sealed class Host : WeenieObject
        {
            public readonly List<string> Events = new List<string>();

            public bool Monster;

            public override string Name => "rig";

            public override bool IsMonster => Monster;

            public override void DoCollision(in ObjCollisionProfile profile, PhysicsObj target)
            {
                Events.Add($"hit {target.Id:X8}");
            }

            public override void DoCollision(in AtkCollisionProfile profile, PhysicsObj target)
            {
                Events.Add($"hit {target.Id:X8}");
            }

            public override void DoCollision(EnvCollisionProfile profile)
            {
                Events.Add("hit the environment");
            }

            public override void OnObjectsVisible(List<PhysicsObj> objs)
            {
                Events.Add("sees " + string.Join(" ", objs.Select(o => o.Id.ToString("X8"))));
            }

            public override void OnObjectVisible(PhysicsObj obj)
            {
                Events.Add($"sees {obj.Id:X8}");
            }
        }

        /// <summary>
        /// The objects of one landblock, which one thread at a time updates.
        /// </summary>
        private sealed class Group
        {
            public readonly List<(PhysicsObj Obj, Host Host)> Objects = new List<(PhysicsObj, Host)>();

            public Inputs Inputs;
            public Landblock Landblock;
            public uint LandblockId;

            public void Update()
            {
                foreach (var (obj, _) in Objects)
                {
                    if (Inputs.Chance(60))
                        obj.SetVelocity(new Vector3(Inputs.Plain(-8.0f, 8.0f), Inputs.Plain(-8.0f, 8.0f), Inputs.Plain(-1.0f, 7.0f)), true);

                    // now and then it is put somewhere else in its landblock: in another cell, where a player looks around anew
                    if (Inputs.Chance(25))
                    {
                        var point = new Vector3(Inputs.Plain(40.0f, 150.0f), Inputs.Plain(40.0f, 150.0f), 0);

                        point.Z = Landblock.GetZ(point) + 0.1f;

                        obj.SetPositionSimple(new WorldPosition(LandDefs.GetOutdoorCell(LandblockId, point), point, Quaternion.Identity), true);
                    }

                    obj.UpdateObject();
                }
            }
        }

        /// <summary>
        /// Landblocks that are far from each other share nothing that an update changes. Loaded, filled and updated by a thread each, tick by
        /// tick, every object ends where it ends when one thread does all of it.
        /// </summary>
        [TestMethod]
        public void LandblocksUpdatedByManyThreads_EndAsWhenUpdatedByOne()
        {
            var data = DatFiles.Require();
            var landblockIds = new List<uint>();

            foreach (var sample in Worlds.Samples().OrderByDescending(s => s.Buildings))
            {
                if (landblockIds.Count < 8 && landblockIds.All(id => BlockDistance(id, sample.Id) > 3))
                    landblockIds.Add(sample.Id);
            }

            Assert.HasCount(8, landblockIds);

            var one = Run(data, landblockIds, parallel: false, out var updatesThatRan, out var known);

            Console.WriteLine($"{one.Count} objects in {landblockIds.Count} landblocks, {updatesThatRan} updates that ran, {known} objects known to the players at the end");

            Assert.IsGreaterThan(150, one.Count);
            Assert.IsGreaterThan(10000, updatesThatRan);
            Assert.IsGreaterThan(1000, known);

            for (var round = 0; round < 3; round++)
            {
                var many = Run(data, landblockIds, parallel: true, out _, out _);

                Assert.HasCount(one.Count, many);

                for (var i = 0; i < one.Count; i++)
                    Assert.AreEqual(one[i], many[i], $"round {round}: the object as one thread leaves it, and as many do");
            }
        }

        private static int BlockDistance(uint a, uint b)
        {
            return Math.Max(Math.Abs((int)(a >> 24) - (int)(b >> 24)), Math.Abs((int)((a >> 16) & 0xFF) - (int)((b >> 16) & 0xFF)));
        }

        private static List<string> Run(PhysicsData data, List<uint> landblockIds, bool parallel, out int updatesThatRan, out int known)
        {
            // a world of its own, so that the run loads everything itself
            var world = new PhysicsWorld(data);
            var groups = new Group[landblockIds.Count];
            var ran = new int[landblockIds.Count];
            var now = 700_000_000.0;

            world.CurrentTime = now;

            Each(groups.Length, parallel, i => groups[i] = Fill(world, landblockIds[i], i));

            for (var step = 0; step < 240; step++)
            {
                now += Tick;
                world.CurrentTime = now;

                Each(groups.Length, parallel, i =>
                {
                    var before = groups[i].Objects.Count(o => o.Obj.UpdateTime == now);

                    groups[i].Update();

                    ran[i] += groups[i].Objects.Count(o => o.Obj.UpdateTime == now) - before;
                });
            }

            updatesThatRan = ran.Sum();
            known = groups.Sum(g => g.Objects.Sum(o => o.Obj.ObjMaint.GetKnownObjectsCount()));

            var result = groups.SelectMany(g => g.Objects).Select(o => Describe(o.Obj, o.Host)).ToList();

            foreach (var group in groups)
            {
                foreach (var (obj, _) in group.Objects)
                    obj.DestroyObject();
            }

            return result;
        }

        private static void Each(int count, bool parallel, Action<int> body)
        {
            if (parallel)
                Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = count }, body);
            else
            {
                for (var i = 0; i < count; i++)
                    body(i);
            }
        }

        private static Group Fill(PhysicsWorld world, uint landblockId, int index)
        {
            var inputs = new Inputs(200 + index);
            var landblock = world.GetLandblock(landblockId);
            var group = new Group { Inputs = inputs, Landblock = landblock, LandblockId = landblockId };

            for (var i = 0; i < 40; i++)
            {
                // away from the edges: nothing is to reach the next landblock
                var point = new Vector3(inputs.Plain(40.0f, 150.0f), inputs.Plain(40.0f, 150.0f), 0);

                point.Z = landblock.GetZ(point) + inputs.Plain(0.05f, 3.0f);

                // every other one is a player, which keeps tables of what it sees, and every fourth a monster
                var id = i % 2 == 0 ? 0x50100001u + (uint)(index * 0x100 + i) : 0x80100000u + (uint)(index * 0x1000 + i);

                var obj = PhysicsObj.MakeObject(world, Setups[inputs.Int(Setups.Length)], id, true);
                var host = new Host { Monster = i % 4 == 1 };

                Assert.IsNotNull(obj);

                obj.SetObjectId(id);
                obj.SetWeenieObj(host);
                obj.SetMotionTableId(0);
                obj.State = States[inputs.Int(States.Length)];

                var cellId = LandDefs.GetOutdoorCell(landblockId, point);

                obj.Position.Cell = cellId;

                if (obj.EnterWorld(new WorldPosition(cellId, point, inputs.Upright())) && obj.CurCell != null)
                    group.Objects.Add((obj, host));
                else
                    obj.DestroyObject();
            }

            return group;
        }

        private static string Describe(PhysicsObj obj, Host host)
        {
            var position = obj.Position;
            var tables = obj.ObjMaint;

            return $"{obj.Id:X8} in {position.Cell:X8} at {Bits(position.Frame.Origin)} turned {Bits(position.Frame.Orientation.X)} {Bits(position.Frame.Orientation.Y)} {Bits(position.Frame.Orientation.Z)} {Bits(position.Frame.Orientation.W)}"
                + $" velocity {Bits(obj.Velocity)} {obj.TransientState} {obj.State} updated {obj.UpdateTime:R}"
                + $" tables {tables.GetKnownObjectsCount()} {tables.GetVisibleObjectsCount()} {tables.GetKnownPlayersCount()} {tables.GetVisibleTargetsCount()} {tables.GetDestructionQueueCount()}"
                + $" told: {string.Join(", ", host.Events)}";
        }

        private static string Bits(Vector3 vector)
        {
            return $"{Bits(vector.X)} {Bits(vector.Y)} {Bits(vector.Z)}";
        }

        private static string Bits(float value)
        {
            return BitConverter.SingleToInt32Bits(value).ToString("X8");
        }

        /// <summary>
        /// A landblock and an indoor cell of it that eight threads ask a new world for at the same moment are made once: all get the same.
        /// </summary>
        [TestMethod]
        public void LandblockAskedForByManyThreads_IsMadeOnce()
        {
            const int Threads = 8;

            var data = DatFiles.Require();
            var samples = Worlds.Samples().Where(s => s.Cells > 20).OrderByDescending(s => s.Buildings).Take(6).ToList();

            for (var round = 0; round < 4; round++)
            {
                var world = new PhysicsWorld(data);

                foreach (var sample in samples)
                {
                    var landblocks = new Landblock[Threads];
                    var cells = new ObjCell[Threads];
                    var cellId = (sample.Id & 0xFFFF0000) | 0x0100;
                    var failures = new ConcurrentQueue<Exception>();

                    using var barrier = new Barrier(Threads);

                    var workers = Enumerable.Range(0, Threads).Select(i => new Thread(() =>
                    {
                        try
                        {
                            barrier.SignalAndWait();

                            // half of them ask for the cell first, which asks for the landblock itself
                            if (i % 2 == 0)
                                landblocks[i] = world.GetLandblock(sample.Id);

                            cells[i] = world.GetLandCell(cellId);
                            landblocks[i] ??= world.GetLandblock(sample.Id);
                        }
                        catch (Exception ex)
                        {
                            failures.Enqueue(ex);
                        }
                    })
                    {
                        IsBackground = true,
                    }).ToList();

                    foreach (var worker in workers)
                        worker.Start();

                    foreach (var worker in workers)
                        Assert.IsTrue(worker.Join(TimeSpan.FromSeconds(120)), $"landblock {sample.Id:X8}: a thread did not come back");

                    Assert.IsTrue(failures.IsEmpty, $"landblock {sample.Id:X8}: {failures.Count} failed, the first with {failures.FirstOrDefault()}");

                    Assert.IsNotNull(landblocks[0]);
                    Assert.IsNotNull(cells[0]);

                    for (var i = 1; i < Threads; i++)
                    {
                        Assert.AreSame(landblocks[0], landblocks[i], $"landblock {sample.Id:X8} as two threads got it");
                        Assert.AreSame(cells[0], cells[i], $"cell {cellId:X8} as two threads got it");
                    }
                }
            }
        }

        /// <summary>
        /// The tables of a few objects are told and asked by eight threads at once. No call fails or waits for ever, a list that is read
        /// is whole, and at the end every table agrees with its copies.
        /// </summary>
        [TestMethod]
        public void TablesToldByManyThreads_StayWhole()
        {
            var data = DatFiles.Require();

            // one thread first: what must hold after any order of calls holds here too
            TellTables(data, threads: 1, calls: 40000);

            TellTables(data, threads: 8, calls: 40000);
        }

        private static void TellTables(PhysicsData data, int threads, int calls)
        {
            var world = new PhysicsWorld(data) { CurrentTime = 800_000_000.0 };
            var objects = new List<PhysicsObj>();

            for (var i = 0; i < 24; i++)
            {
                // players, monsters and things
                var id = i % 3 == 0 ? 0x50200001u + (uint)i : 0x80200000u + (uint)i;
                var obj = new PhysicsObj(world);

                obj.SetObjectId(id);
                obj.SetWeenieObj(new Host { Monster = i % 3 == 1 });

                objects.Add(obj);
            }

            var failures = new ConcurrentQueue<Exception>();
            var workers = new List<Thread>();

            for (var t = 0; t < threads; t++)
            {
                var number = t;

                var worker = new Thread(() =>
                {
                    try
                    {
                        Tell(world, objects, new Random(300 + number), calls, keepsTheClock: number == 0);
                    }
                    catch (Exception ex)
                    {
                        failures.Enqueue(ex);
                    }
                })
                {
                    IsBackground = true,
                };

                workers.Add(worker);
            }

            foreach (var worker in workers)
                worker.Start();

            foreach (var worker in workers)
                Assert.IsTrue(worker.Join(TimeSpan.FromSeconds(120)), $"{threads} threads: one did not come back, which a deadlock or a table that was written by two at once explains");

            Assert.IsTrue(failures.IsEmpty, $"{threads} threads: {failures.Count} failed, the first with {failures.FirstOrDefault()}");

            var entries = 0;

            foreach (var obj in objects)
            {
                var tables = obj.ObjMaint;
                var what = $"{threads} threads, {obj.Id:X8}: ";

                // the copies that are read without the lock are the tables
                Assert.AreEqual(tables.GetKnownPlayersCount(), tables.GetKnownPlayers().Length, what + "the known players and their copy");
                Assert.AreEqual(tables.GetVisibleTargetsCount(), tables.GetVisibleTargets().Length, what + "the targets and their copy");

                foreach (var target in tables.GetVisibleTargets())
                    Assert.IsTrue(tables.VisibleTargetsContainsKey(target.Id), what + $"the target {target.Id:X8} and the copy of the ids");

                entries += tables.GetKnownObjectsCount() + tables.GetVisibleObjectsCount() + tables.GetKnownPlayersCount() + tables.GetVisibleTargetsCount();
            }

            Console.WriteLine($"{threads} threads, {calls} calls each: {entries} entries in the tables at the end");

            Assert.IsGreaterThan(20, entries);
        }

        private static void Tell(PhysicsWorld world, List<PhysicsObj> objects, Random random, int calls, bool keepsTheClock)
        {
            var list = new List<PhysicsObj>();
            var created = new List<PhysicsObj>();
            var queue = new List<KeyValuePair<PhysicsObj, double>>();
            var ids = new HashSet<uint>();

            for (var call = 0; call < calls; call++)
            {
                // the clock runs, so that objects that are no longer seen are forgotten on the way
                if (keepsTheClock && call % 40 == 0)
                    world.CurrentTime += 0.5;

                var obj = objects[random.Next(objects.Count)];
                var other = objects[random.Next(objects.Count)];
                var third = objects[random.Next(objects.Count)];

                if (ReferenceEquals(obj, other))
                    continue;

                var tables = obj.ObjMaint;

                switch (random.Next(22))
                {
                    case 0:
                    case 1:
                        tables.AddKnownObject(other);
                        break;

                    case 2:
                        tables.RemoveKnownObject(other);
                        break;

                    case 3:
                    case 4:
                        tables.AddVisibleObject(other);
                        break;

                    case 5:
                        tables.RemoveVisibleObject(other);
                        break;

                    case 6:
                        list.Clear();
                        created.Clear();
                        list.Add(other);

                        if (!ReferenceEquals(third, obj) && !ReferenceEquals(third, other))
                            list.Add(third);

                        tables.AddVisibleObjects(list, created);
                        break;

                    case 7:
                    case 8:
                        list.Clear();
                        list.Add(other);
                        tables.AddVisibleTargets(list);
                        break;

                    case 9:
                        tables.AddRetaliateTarget(other);
                        break;

                    case 10:
                        tables.ClearRetaliateTargets();
                        break;

                    case 11:
                        tables.RemoveObject(other);
                        break;

                    case 12:
                        tables.AddObjectToBeDestroyed(other);
                        break;

                    case 13:
                        tables.RemoveObjectToBeDestroyed(other);
                        break;

                    case 14:
                        list.Clear();
                        tables.DestroyObjects(list);
                        break;

                    case 15:
                        tables.RemoveKnownPlayer(other);
                        break;

                    case 16:
                        tables.RemoveStalePlayer(other);
                        break;

                    case 17:
                    case 18:
                        ids.Clear();

                        foreach (var player in tables.GetKnownPlayers())
                        {
                            if (player == null || !ids.Add(player.Id))
                                throw new InvalidOperationException($"the known players of {obj.Id:X8} were read with a gap or with one twice");
                        }

                        break;

                    case 19:
                    case 20:
                        ids.Clear();

                        foreach (var target in tables.GetVisibleTargets())
                        {
                            if (target == null || !ids.Add(target.Id))
                                throw new InvalidOperationException($"the targets of {obj.Id:X8} were read with a gap or with one twice");
                        }

                        tables.VisibleTargetsContainsKey(other.Id);
                        break;

                    default:
                        list.Clear();
                        tables.GetKnownObjectsValues(list);
                        tables.GetVisibleObjectsValues(list);
                        tables.GetRetaliateTargetsValues(list);

                        if (list.Contains(null))
                            throw new InvalidOperationException($"the tables of {obj.Id:X8} were read with a gap");

                        queue.Clear();
                        tables.GetDestructionQueue(queue);

                        tables.KnownObjectsContainsKey(other.Id);
                        tables.RetaliateTargetsContainsKey(other.Id);
                        break;
                }
            }
        }
    }
}
