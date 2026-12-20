using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader;
using ACE.DatLoader.FileTypes;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using AnimationHook = global::ACE.DatLoader.Entity.AnimationHook;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using TransientStateFlags = global::ACE.Physics.Common.TransientStateFlags;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Scripts in a client's world: the host is told of each hook of a script when it is due.<para />
    /// There is nothing to compare with. The code is written from the retail client, and these tests show that it does what that code
    /// is read to do: they cannot show that the reading is right.
    /// </summary>
    [TestClass]
    public class ScriptTests
    {
        // a client's world updates its objects every thirtieth of a second
        private const double Late = 0.05;

        // what the host was told of the scripts under test, and their hooks: an object's own animation has hooks too
        private readonly List<(double Time, PhysicsObj Obj, AnimationHook Hook)> told = new List<(double, PhysicsObj, AnimationHook)>();
        private readonly HashSet<AnimationHook> watched = new HashSet<AnimationHook>(ReferenceEqualityComparer.Instance);

        private ClientRig rig;
        private PhysicsWorld world;

        [TestInitialize]
        public void SetUp()
        {
            rig = new ClientRig(810_000_000.0, 0x80050100);
            world = rig.World;

            world.AnimationHookSink = (obj, hook) =>
            {
                Assert.IsFalse(IsThePhysicsOwn(hook), $"the host was told of a hook that is the physics' own: {hook.HookType}");

                if (watched.Contains(hook))
                    told.Add((rig.Now, obj, hook));
            };
        }

        [TestCleanup]
        public void TearDown()
        {
            // without the dat files SetUp ends before there is a rig
            if (world != null)
                world.AnimationHookSink = null;

            rig?.Dispose();
        }

        [TestMethod]
        public void AScriptIsPlayedHookByHookAtItsTimes()
        {
            var obj = Place(96.0f);
            var played = 0;

            foreach (var script in PlainScripts().Take(20))
            {
                Watch(script);

                var start = rig.Now;

                Assert.IsTrue(obj.PlayScript(script.Id));

                rig.Simulate(Length(script) + 0.2);

                AssertTold(script, obj, start, 0, $"script {script.Id:X8}");

                Assert.AreEqual(script.ScriptData.Count, told.Count, $"script {script.Id:X8}: more was told than it holds");

                told.Clear();
                watched.Clear();
                played++;
            }

            Assert.IsGreaterThan(10, played);
        }

        [TestMethod]
        public void AScriptWaitsForTheOnesBeforeIt()
        {
            var obj = Place(96.0f);
            var scripts = PlainScripts().Take(3).Select(Watch).ToList();
            var start = rig.Now;

            foreach (var script in scripts)
                Assert.IsTrue(obj.PlayScript(script.Id));

            rig.Simulate(scripts.Sum(Length) + 0.2);

            // each starts when the one before it has played its last hook
            var first = 0;

            foreach (var script in scripts)
            {
                AssertTold(script, obj, start, first, $"script {script.Id:X8}");

                start += Length(script);
                first += script.ScriptData.Count;
            }

            Assert.AreEqual(first, told.Count);

            // and when all are played the next starts at once, and the ones after it wait again
            told.Clear();
            start = rig.Now;

            foreach (var script in scripts)
                Assert.IsTrue(obj.PlayScript(script.Id));

            rig.Simulate(scripts.Sum(Length) + 0.2);

            first = 0;

            foreach (var script in scripts)
            {
                AssertTold(script, obj, start, first, $"script {script.Id:X8}, after the others");

                start += Length(script);
                first += script.ScriptData.Count;
            }

            Assert.AreEqual(first, told.Count);
        }

        [TestMethod]
        public void AScriptGoesOnForAnObjectThatRests()
        {
            var obj = Place(30.0f);
            var player = Place(160.0f);
            var script = Watch(PlainScripts().First());

            // far from the player nothing moves
            world.PlayerObject = player;

            rig.Simulate(0.5);

            Assert.AreEqual((TransientStateFlags)0, obj.TransientState & TransientStateFlags.Active, "the object is not at rest");

            told.Clear();

            var start = rig.Now;

            Assert.IsTrue(obj.PlayScript(script.Id));

            rig.Simulate(Length(script) + 0.2);

            Assert.AreEqual((TransientStateFlags)0, obj.TransientState & TransientStateFlags.Active, "the object is not at rest");

            AssertTold(script, obj, start, 0, "an object at rest");
        }

        [TestMethod]
        public void TheScriptTableNamesTheScriptForAKindAndAStrength()
        {
            var obj = Place(96.0f);
            var (tableId, kind, scripts) = TableEntry();

            foreach (var script in scripts)
                Watch(script.Script);

            Assert.IsFalse(obj.PlayScript(kind, scripts[0].Mod), "a script was played without a table");

            obj.SetScriptTableId(tableId);

            var lowest = float.NegativeInfinity;

            for (var i = 0; i < scripts.Count; i++)
            {
                // the first script that is strong enough: at its own strength, and between the one before it and its own
                AssertChosen(obj, scripts[i].Script, () => obj.PlayScript(kind, scripts[i].Mod), $"strength {scripts[i].Mod}");

                if (!float.IsNegativeInfinity(lowest))
                    AssertChosen(obj, scripts[i].Script, () => obj.PlayScript(kind, (lowest + scripts[i].Mod) / 2), $"between {lowest} and {scripts[i].Mod}");

                lowest = scripts[i].Mod;
            }

            Assert.IsFalse(obj.PlayScript(kind, lowest + 1.0f), "no script is strong enough");

            // the default script is a kind and a strength of the same table
            obj.DefaultScript = kind;
            obj.DefaultScriptIntensity = scripts[scripts.Count - 1].Mod;

            AssertChosen(obj, scripts[scripts.Count - 1].Script, () => obj.PlayDefaultScript(), "the default script");

            obj.SetScriptTableId(0);

            told.Clear();

            Assert.IsFalse(obj.PlayDefaultScript(), "a script was played after the table was taken away");

            rig.Simulate(1.0);

            Assert.AreEqual(0, told.Count, "something was told after the table was taken away");
        }

        [TestMethod]
        public void ADelayedScriptStartsWithinItsDelay()
        {
            var obj = Place(96.0f);
            var script = Watch(PlainScripts().First());

            // no delay: at once
            var start = rig.Now;

            obj.CallPes(script.Id, 0);

            rig.Simulate(Length(script) + 0.2);

            AssertTold(script, obj, start, 0, "without a delay");

            var longest = 0.0;

            for (var round = 0; round < 20; round++)
            {
                const double Delay = 0.5;

                told.Clear();
                start = rig.Now;

                obj.CallPes(script.Id, Delay);

                rig.Simulate(Delay + Length(script) + 0.2);

                Assert.AreEqual(script.ScriptData.Count, told.Count, "the delayed script was not played once");

                var waited = told[0].Time - start;

                Assert.IsTrue(waited > 0 && waited <= Delay + Late, $"the script started {waited} s after it was called");

                AssertTold(script, obj, told[0].Time - Late, 0, "with a delay", 2 * Late);

                longest = Math.Max(longest, waited);
            }

            // the delay is drawn anew each time, from no time to the whole of it
            Assert.IsGreaterThan(0.1, longest, "of twenty delays of up to half a second none was longer than a tenth");
        }

        [TestMethod]
        public void AScriptThatCallsItselfGoesOn()
        {
            var portal = DatManager.PortalDat;
            var played = 0;

            // an effect that lasts is a script whose last hook calls the script again
            foreach (var id in portal.AllFiles.Keys.Where(key => key >> 24 == 0x33).OrderBy(key => key))
            {
                var script = portal.ReadFromDat<PhysicsScript>(id);
                var last = script.ScriptData[script.ScriptData.Count - 1].Hook as global::ACE.DatLoader.Entity.AnimationHooks.CallPESHook;

                if (last == null || last.PES != id || last.Pause != 0 || Length(script) < 0.5 || Length(script) > 2.0 || script.ScriptData.Count(data => IsThePhysicsOwn(data.Hook)) != 1)
                    continue;

                var obj = Place(40.0f + 12.0f * played);

                watched.Clear();
                Watch(script);

                var start = rig.Now;

                Assert.IsTrue(obj.PlayScript(id));

                rig.Simulate(3 * Length(script) + 0.3);

                // three times and no more, each a script's length after the one before it, however late a hook was told
                var mine = told.Where(entry => ReferenceEquals(entry.Obj, obj)).ToList();
                var hooks = script.ScriptData.Where(data => !IsThePhysicsOwn(data.Hook)).ToList();

                Assert.IsTrue(mine.Count >= 3 * hooks.Count && mine.Count <= 4 * hooks.Count, $"script {id:X8}: {mine.Count} hooks were told of {hooks.Count} in three rounds");

                for (var i = 0; i < mine.Count; i++)
                {
                    var data = hooks[i % hooks.Count];
                    var after = mine[i].Time - (start + (i / hooks.Count) * Length(script) + data.StartTime);

                    Assert.AreSame(data.Hook, mine[i].Hook, $"script {id:X8}: hook {i}");
                    Assert.IsTrue(after >= -1e-6 && after <= Late, $"script {id:X8}: hook {i} came {after} s after it was due");
                }

                told.Clear();

                if (++played == 4)
                    break;
            }

            Assert.AreEqual(4, played);
        }

        [TestMethod]
        public void WithoutSomeoneToTellNoScriptIsPlayed()
        {
            var obj = Place(96.0f);
            var script = Watch(PlainScripts().First());

            // an object in no cell plays nothing, and says yes
            var nowhere = new PhysicsObj(world);

            Assert.IsTrue(nowhere.PlayScript(script.Id));

            // nobody listens
            var sink = world.AnimationHookSink;

            world.AnimationHookSink = null;

            Assert.IsFalse(obj.PlayScript(script.Id), "a script is played for nobody");

            obj.CallPes(script.Id, 0);
            obj.CallPes(script.Id, 0.1);

            world.AnimationHookSink = sink;

            rig.Simulate(Length(script) + 0.5);

            Assert.AreEqual(0, told.Count, "a script was played that was asked for while nobody listened");

            // a server's world plays none, whoever listens
            var server = new PhysicsWorld(DatFiles.Require()) { CurrentTime = rig.Now };
            var toldByServer = 0;

            server.AnimationHookSink = (teller, hook) => toldByServer++;

            var serverObj = new PhysicsObj(server);

            serverObj.MakeAnimObject(ClientRig.Human, true);
            serverObj.SetObjectId(0x80050001);
            serverObj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;
            serverObj.Position.Cell = obj.Position.Cell;

            try
            {
                Assert.IsTrue(serverObj.EnterWorld(new WorldPosition(obj.Position.Cell, obj.Position.Frame)) && serverObj.CurCell != null, "the server's object found no place");

                Assert.IsFalse(serverObj.PlayScript(script.Id), "a server plays a script");

                serverObj.CallPes(script.Id, 0);
                serverObj.CallPes(script.Id, 0.1);

                for (var i = 0; i < 60; i++)
                {
                    server.CurrentTime += ClientRig.Tick * 2;
                    serverObj.UpdateObject();
                }

                Assert.AreEqual(0, toldByServer, "a server's world told of a hook of a script");
            }
            finally
            {
                serverObj.DestroyObject();
            }
        }

        private PhysicsObj Place(float x)
        {
            var obj = rig.Place(x);

            told.Clear();

            return obj;
        }

        private PhysicsScript Watch(PhysicsScript script)
        {
            foreach (var data in script.ScriptData)
                watched.Add(data.Hook);

            return script;
        }

        private static double Length(PhysicsScript script)
        {
            return script.ScriptData[script.ScriptData.Count - 1].StartTime;
        }

        // the end of an animation and the scripts are the physics' to do: the host is not told of them
        private static bool IsThePhysicsOwn(AnimationHook hook)
        {
            return hook.HookType is AnimationHookType.AnimationDone or AnimationHookType.DefaultScript or AnimationHookType.DefaultScriptPart or AnimationHookType.CallPES;
        }

        /// <summary>
        /// Scripts of the dat with several hooks at different times, the first at once, and all of them for the host.
        /// </summary>
        private static IEnumerable<PhysicsScript> PlainScripts()
        {
            var portal = DatManager.PortalDat;

            return portal.AllFiles.Keys.Where(id => id >> 24 == 0x33).OrderBy(id => id)
                .Select(id => portal.ReadFromDat<PhysicsScript>(id))
                .Where(script => script.ScriptData.Count >= 3 && script.ScriptData[0].StartTime == 0 && Length(script) >= 0.3 && Length(script) <= 2.0 &&
                    script.ScriptData.Select(data => data.StartTime).Distinct().Count() >= 3 && !script.ScriptData.Any(data => IsThePhysicsOwn(data.Hook)));
        }

        /// <summary>
        /// An entry of a script table of the dat with scripts for several strengths, each short and told apart by its first hook.
        /// </summary>
        private (uint TableId, PlayScript Kind, List<(float Mod, PhysicsScript Script)> Scripts) TableEntry()
        {
            var portal = DatManager.PortalDat;

            foreach (var id in portal.AllFiles.Keys.Where(key => key >> 24 == 0x34).OrderBy(key => key))
            {
                foreach (var entry in portal.ReadFromDat<PhysicsScriptTable>(id).ScriptTable.OrderBy(pair => pair.Key))
                {
                    var scripts = entry.Value.Scripts.Select(script => (script.Mod, Script: world.Data.GetScript(script.ScriptId))).ToList();

                    if (scripts.Count < 2 || scripts.Any(script => script.Script == null || Length(script.Script) > 2.0 || script.Script.ScriptData[0].StartTime > 0.2 || script.Script.ScriptData.Any(data => IsThePhysicsOwn(data.Hook))))
                        continue;

                    if (scripts.Select(script => script.Script.ScriptData[0].Hook).Distinct().Count() != scripts.Count || !scripts.Zip(scripts.Skip(1), (a, b) => a.Mod < b.Mod).All(ascending => ascending))
                        continue;

                    return (id, (PlayScript)entry.Key, scripts);
                }
            }

            Assert.Fail("no script table of the dat has such an entry");

            return default;
        }

        // the hooks of a script were told, in their order and each at its time, beginning with the entry of an index
        private void AssertTold(PhysicsScript script, PhysicsObj obj, double start, int first, string what, double late = Late)
        {
            Assert.IsGreaterThanOrEqualTo(first + script.ScriptData.Count, told.Count, $"{what}: fewer hooks were told than the script holds");

            for (var i = 0; i < script.ScriptData.Count; i++)
            {
                var entry = told[first + i];
                var after = entry.Time - (start + script.ScriptData[i].StartTime);

                Assert.AreSame(script.ScriptData[i].Hook, entry.Hook, $"{what}: hook {i}");
                Assert.AreSame(obj, entry.Obj, $"{what}: hook {i}");
                Assert.IsTrue(after >= -1e-6 && after <= late, $"{what}: hook {i} came {after} s after it was due");
            }
        }

        // a call plays the script that is expected: its first hook is the first that is told
        private void AssertChosen(PhysicsObj obj, PhysicsScript expected, Func<bool> play, string what)
        {
            told.Clear();

            Assert.IsTrue(play(), $"{what}: nothing was played");

            rig.Simulate(Length(expected) + 0.3);

            Assert.IsGreaterThan(0, told.Count, $"{what}: nothing was told");
            Assert.AreSame(expected.ScriptData[0].Hook, told[0].Hook, $"{what}: another script was played than {expected.Id:X8}");
            Assert.AreEqual(expected.ScriptData.Count, told.Count, $"{what}: script {expected.Id:X8}");
        }
    }
}
