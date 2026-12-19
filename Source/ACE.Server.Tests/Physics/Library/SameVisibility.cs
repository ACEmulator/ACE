using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using ACE.Physics.Common;

using OldPhysicsObj = global::ACE.Server.Physics.PhysicsObj;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Compares what the server and the library keep for an object about the objects around it: who knows whom, who sees whom, what is to
    /// be forgotten and when, and who may attack whom. The order within a table counts: it is the order in which a server goes through it.
    /// </summary>
    internal static class SameVisibility
    {
        // the library makes an object's tables when they are first asked for: the test must not be what asks
        private static readonly FieldInfo Tables = typeof(PhysicsObj).GetField("objMaint", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <returns>How many entries the tables hold.</returns>
        public static int Assert(OldPhysicsObj old, PhysicsObj obj, string what)
        {
            var expected = old.ObjMaint;
            var actual = (ObjectMaint)Tables.GetValue(obj);
            var list = new List<PhysicsObj>();

            var entries = 0;

            entries += Same(expected.GetKnownObjectsValues(), actual, m => m.GetKnownObjectsValues(list), list, what + " known objects");
            entries += Same(expected.GetVisibleObjectsValues(), actual, m => m.GetVisibleObjectsValues(list), list, what + " visible objects");
            entries += Same(expected.GetKnownPlayersValues(), actual, m => list.AddRange(m.GetKnownPlayers().ToArray()), list, what + " known players");
            entries += Same(expected.GetVisibleTargetsValues(), actual, m => list.AddRange(m.GetVisibleTargets().ToArray()), list, what + " visible targets");
            entries += Same(expected.GetRetaliateTargetsValues(), actual, m => m.GetRetaliateTargetsValues(list), list, what + " retaliate targets");

            var queue = new List<KeyValuePair<PhysicsObj, double>>();

            if (actual != null)
                actual.GetDestructionQueue(queue);

            SameBits.Assert(
                string.Join(" ", expected.GetDestructionQueueCopy().Select(e => $"{e.Key.ID:X8}@{BitConverter.DoubleToInt64Bits(e.Value):X}")),
                string.Join(" ", queue.Select(e => $"{e.Key.Id:X8}@{BitConverter.DoubleToInt64Bits(e.Value):X}")),
                what + " destruction queue");

            entries += queue.Count;

            if (actual == null)
                return entries;

            SameBits.Assert(expected.GetKnownObjectsCount(), actual.GetKnownObjectsCount(), what + " known objects count");
            SameBits.Assert(expected.GetVisibleObjectsCount(), actual.GetVisibleObjectsCount(), what + " visible objects count");
            SameBits.Assert(expected.GetDestructionQueueCount(), actual.GetDestructionQueueCount(), what + " destruction queue count");
            SameBits.Assert(expected.GetKnownPlayersCount(), actual.GetKnownPlayersCount(), what + " known players count");
            SameBits.Assert(expected.GetVisibleTargetsCount(), actual.GetVisibleTargetsCount(), what + " visible targets count");
            SameBits.Assert(expected.GetRetaliateTargetsCount(), actual.GetRetaliateTargetsCount(), what + " retaliate targets count");

            // asked of the tables one by one, for what is in a table and for what is not
            foreach (var id in expected.GetKnownObjectsValues().Select(o => o.ID).Append(old.ID).Append(0u))
            {
                SameBits.Assert(expected.KnownObjectsContainsKey(id), actual.KnownObjectsContainsKey(id), $"{what} knows {id:X8}");
                SameBits.Assert(expected.VisibleObjectsContainsKey(id), actual.VisibleObjectsContainsKey(id), $"{what} sees {id:X8}");
                SameBits.Assert(expected.VisibleTargetsContainsKey(id), actual.VisibleTargetsContainsKey(id), $"{what} may attack {id:X8}");
                SameBits.Assert(expected.RetaliateTargetsContainsKey(id), actual.RetaliateTargetsContainsKey(id), $"{what} retaliates against {id:X8}");
                SameBits.Assert(expected.GetKnownObject(id)?.ID ?? 0, actual.GetKnownObject(id)?.Id ?? 0, $"{what} known object {id:X8}");
            }

            return entries;
        }

        private static int Same(List<OldPhysicsObj> expected, ObjectMaint actual, Action<ObjectMaint> fill, List<PhysicsObj> list, string what)
        {
            list.Clear();

            if (actual != null)
                fill(actual);

            SameBits.Assert(string.Join(" ", expected.Select(o => o.ID.ToString("X8"))), string.Join(" ", list.Select(o => o.Id.ToString("X8"))), what);

            return list.Count;
        }
    }
}
