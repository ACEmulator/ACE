using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Physics;
using ACE.Server.Physics.Common;

namespace ACE.Server.Tests.Physics
{
    /// <summary>
    /// GetKnownPlayersValues, GetKnownPlayersValuesAsPlayer, VisibleTargetsContainsKey and GetVisibleTargetsValuesOfTypeCreature
    /// read lock-free copies of KnownPlayers and VisibleTargets.
    /// This drives ObjectMaint through random operations and compares the copies, after every step and for every object,
    /// with the readers that go to the tables under the lock.
    /// </summary>
    [TestClass]
    public class ObjectMaintSnapshotTests
    {
        private const uint FirstPlayer = 0x50000001;

        private static PhysicsObj Make(uint id) => new PhysicsObj { ID = id, WeenieObj = WeenieObject.DummyObject };

        [TestMethod]
        public void Snapshots_MatchTheTables_AfterRandomOperations()
        {
            var random = new Random(1);
            var players = Enumerable.Range(0, 5).Select(i => Make(FirstPlayer + (uint)i)).ToList();
            var others = Enumerable.Range(0, 9).Select(i => Make(0x80000001 + (uint)i)).ToList();
            var checks = 0;

            for (var step = 0; step < 40000; step++)
            {
                var all = players.Concat(others).ToList();
                var player = players[random.Next(players.Count)];
                var a = all[random.Next(all.Count)];
                var b = all[random.Next(all.Count)];

                if (ReferenceEquals(a, b) || ReferenceEquals(player, b))
                    continue;

                switch (random.Next(13))
                {
                    case 0: player.ObjMaint.AddKnownObject(b); break;
                    case 1: player.ObjMaint.RemoveKnownObject(b, random.Next(2) == 0); break;
                    case 2: player.ObjMaint.AddVisibleObject(b); break;
                    case 3: player.ObjMaint.RemoveVisibleObject(b, random.Next(2) == 0); break;
                    // only players are accepted as the visible targets of an ordinary object
                    case 4: a.ObjMaint.AddVisibleTargets(new[] { b, player }.Where(o => o.IsPlayer && !ReferenceEquals(o, a)).Distinct().ToList()); break;
                    case 5: a.ObjMaint.RemoveObject(b, random.Next(2) == 0); break;
                    case 6: a.ObjMaint.AddRetaliateTarget(b); break;
                    case 7: a.ObjMaint.ClearRetaliateTargets(); break;
                    case 8: a.ObjMaint.RemoveStalePlayer(b); break;
                    case 9: a.ObjMaint.RemoveKnownPlayer(b); break;
                    case 10: a.ObjMaint.AddKnownPlayers(new[] { player }.Where(o => !ReferenceEquals(o, a)).ToList()); break;
                    case 11: a.ObjMaint.AddVisibleObjects(new List<PhysicsObj> { b }); break;
                    case 12:
                        if (random.Next(25) != 0)
                            break;

                        // the object is destroyed, and a new one comes back under the same guid
                        a.ObjMaint.DestroyObject();

                        var list = players.Contains(a) ? players : others;
                        list[list.IndexOf(a)] = Make(a.ID);
                        break;
                }

                foreach (var obj in all)
                {
                    var table = obj.ObjMaint.GetKnownPlayersWhere(_ => true).Select(kvp => kvp.Value).ToList();
                    var snapshot = obj.ObjMaint.GetKnownPlayersValues();

                    Assert.IsTrue(table.SequenceEqual(snapshot), $"known players of {obj.ID:X8} at step {step}: table {table.Count}, snapshot {snapshot.Count}");

                    var targets = obj.ObjMaint.GetVisibleTargetsValues().Select(v => v.ID).ToHashSet();

                    foreach (var other in all)
                        Assert.AreEqual(targets.Contains(other.ID), obj.ObjMaint.VisibleTargetsContainsKey(other.ID), $"visible target {other.ID:X8} of {obj.ID:X8} at step {step}");

                    Assert.IsFalse(obj.ObjMaint.VisibleTargetsContainsKey(0x12345678));

                    // the copy that GetVisibleTargetsValuesOfTypeCreature reads
                    var values = (PhysicsObj[])typeof(ObjectMaint).GetMethod("GetVisibleTargetValuesSnapshot", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(obj.ObjMaint, null);
                    Assert.IsTrue(obj.ObjMaint.GetVisibleTargetsValues().SequenceEqual(values), $"visible target values of {obj.ID:X8} at step {step}");
                    Assert.AreEqual(0, obj.ObjMaint.GetVisibleTargetsValuesOfTypeCreature().Count);
                    checks += targets.Count + table.Count;
                }
            }

            // the run must have exercised non-empty tables
            Assert.IsTrue(checks > 10000, $"only {checks} entries were compared");
        }
    }
}
