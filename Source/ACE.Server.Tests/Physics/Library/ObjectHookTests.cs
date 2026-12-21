using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader;
using ACE.DatLoader.Entity.AnimationHooks;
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
    /// What an animation frame or a script asks for that changes the object itself: whether it can be walked through and seen, its size,
    /// its turn rate. A client's world carries it out and a server's does not.<para />
    /// There is nothing to compare with. The code is written from the retail client, and these tests show that it does what that code
    /// is read to do: they cannot show that the reading is right.
    /// </summary>
    [TestClass]
    public class ObjectHookTests
    {
        private readonly List<AnimationHook> told = new List<AnimationHook>();

        private ClientRig rig;
        private PhysicsWorld world;

        [TestInitialize]
        public void SetUp()
        {
            rig = new ClientRig(840_000_000.0, 0x80070100);
            world = rig.World;

            world.AnimationHookSink = (obj, hook) => told.Add(hook);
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
        public void AHookMakesTheObjectEtherealAndSolidAgain()
        {
            var obj = rig.Place(96.0f);

            Assert.AreEqual((PhysicsState)0, obj.State & PhysicsState.Ethereal);

            Ask(obj, Hook(AnimationHookType.Ethereal, 1));

            Assert.AreNotEqual((PhysicsState)0, obj.State & PhysicsState.Ethereal, "the object can still be run into");

            Ask(obj, Hook(AnimationHookType.Ethereal, 0));

            Assert.AreEqual((PhysicsState)0, obj.State & PhysicsState.Ethereal, "the object can still be walked through");
            Assert.AreEqual((TransientStateFlags)0, obj.TransientState & TransientStateFlags.CheckEthereal);
        }

        [TestMethod]
        public void AHookHidesTheObjectFromTheEyeAndShowsItAgain()
        {
            var obj = rig.Place(96.0f);

            Assert.AreEqual((PhysicsState)0, obj.State & PhysicsState.NoDraw);

            Ask(obj, Hook(AnimationHookType.NoDraw, 1u));

            Assert.AreNotEqual((PhysicsState)0, obj.State & PhysicsState.NoDraw);

            Ask(obj, Hook(AnimationHookType.NoDraw, 0u));

            Assert.AreEqual((PhysicsState)0, obj.State & PhysicsState.NoDraw);
        }

        [TestMethod]
        public void AHookSetsTheTurnRate()
        {
            var obj = rig.Place(96.0f);

            Ask(obj, Hook(AnimationHookType.SetOmega, 0.0f, 0.0f, 1.5f));

            Assert.AreEqual(new Vector3(0, 0, 1.5f), obj.Omega);
        }

        [TestMethod]
        public void AHookChangesTheSizeOverItsTime()
        {
            var obj = rig.Place(96.0f);

            Assert.AreEqual(1.0f, obj.Scale);

            // without a time: at once
            Ask(obj, Hook(AnimationHookType.Scale, 2.0f, 0.0f));

            AssertSize(obj, 2.0f);

            // over a second: step by step, and the time counts from the update that played the hook
            Ask(obj, Hook(AnimationHookType.Scale, 0.5f, 1.0f));

            AssertSize(obj, 2.0f);

            var created = obj.PhysicsTimerCurrentTime;
            var sizes = 0;

            for (var i = 0; i < 80; i++)
            {
                Assert.IsTrue(rig.Step(obj, ClientRig.Tick));

                var fraction = Math.Min(obj.PhysicsTimerCurrentTime - created, 1.0);

                AssertSize(obj, (float)(2.0 - 1.5 * fraction), 1e-5f);

                if (fraction > 0.0 && fraction < 1.0)
                    sizes++;
            }

            Assert.IsGreaterThan(50, sizes);
            AssertSize(obj, 0.5f);
        }

        [TestMethod]
        public void OfTwoChangesOfSizeTheOlderIsSeenWhileItLasts()
        {
            var obj = rig.Place(96.0f);

            Ask(obj, Hook(AnimationHookType.Scale, 0.5f, 1.0f));

            var first = obj.PhysicsTimerCurrentTime;

            for (var i = 0; i < 12; i++)
                Assert.IsTrue(rig.Step(obj, ClientRig.Tick));

            Ask(obj, Hook(AnimationHookType.Scale, 3.0f, 2.0f));

            // the second starts from the size the object has in the update that plays its hook
            var second = obj.PhysicsTimerCurrentTime;
            var from = 1.0 - 0.5 * (second - first);

            AssertSize(obj, (float)from, 1e-5f);
            var olderEnded = false;
            var newerSeen = 0;

            for (var i = 0; i < 150; i++)
            {
                Assert.IsTrue(rig.Step(obj, ClientRig.Tick));

                var now = obj.PhysicsTimerCurrentTime;

                // retail goes through its hooks from the newest to the oldest, so the oldest has the last word, its last step included
                if (!olderEnded)
                {
                    AssertSize(obj, (float)(1.0 - 0.5 * Math.Min(now - first, 1.0)), 1e-5f);

                    olderEnded = now - first >= 1.0;
                }
                else
                {
                    var fraction = Math.Min((now - second) / 2.0, 1.0);

                    AssertSize(obj, (float)(from + (3.0 - from) * fraction), 1e-5f);

                    if (fraction < 1.0)
                        newerSeen++;
                }
            }

            Assert.IsGreaterThan(20, newerSeen);
            AssertSize(obj, 3.0f);
        }

        [TestMethod]
        public void AScriptChangesTheSizeToo()
        {
            var obj = rig.Place(96.0f);
            var portal = DatManager.PortalDat;
            var played = 0;

            foreach (var id in portal.AllFiles.Keys.Where(key => key >> 24 == 0x33).OrderBy(key => key))
            {
                var script = portal.ReadFromDat<PhysicsScript>(id);
                var length = script.ScriptData[script.ScriptData.Count - 1].StartTime;

                // one change of size, and nothing else that is the physics' own
                if (script.ScriptData.Count(data => data.Hook is ScaleHook) != 1 || length > 2.0 || script.ScriptData.Any(data => data.Hook.HookType is AnimationHookType.DefaultScript or AnimationHookType.DefaultScriptPart or AnimationHookType.CallPES or AnimationHookType.NoDraw))
                    continue;

                var hook = (ScaleHook)script.ScriptData.First(data => data.Hook is ScaleHook).Hook;

                if (hook.Time > 2.0f || hook.End == obj.Scale)
                    continue;

                told.Clear();

                Assert.IsTrue(obj.PlayScript(id));

                rig.Simulate(length + hook.Time + 0.3);

                AssertSize(obj, hook.End);

                Assert.IsFalse(told.Any(toldHook => ReferenceEquals(toldHook, hook)), $"script {id:X8}: the host was told of the change of size");

                if (++played == 6)
                    break;
            }

            Assert.IsGreaterThan(2, played);
        }

        [TestMethod]
        public void AStaticObjectTurnsByItsWholeTurnRateAtEachStep()
        {
            // a world of its own, in which nothing else moves the time on
            var own = new PhysicsWorld(DatFiles.Require(), PhysicsRole.Client) { CurrentTime = rig.Now, UpdateAllParts = true };

            // the dat has static objects whose own animation sets a turn rate in its first frame: a few hundredths, which is a turn in some seconds
            // when it is taken at each step, and one in minutes when it is taken for each second
            global::ACE.Physics.Common.Landblock landblock = null;
            PhysicsObj obj = null;
            SetOmegaHook hook = null;

            foreach (var sample in Worlds.Samples().Where(s => s.Objects > 0))
            {
                landblock = own.GetLandblock(sample.Id);

                if (landblock == null)
                    continue;

                foreach (var candidate in landblock.StaticObjects.Where(o => (o.State & PhysicsState.HasDefaultAnim) != 0 && o.PartArray.Sequence.CurrAnim != null))
                {
                    var animation = candidate.PartArray.Sequence.CurrAnim.Value;

                    hook = animation.GetPartFrame(animation.LowFrame).Hooks.OfType<SetOmegaHook>().FirstOrDefault();

                    if (hook != null)
                    {
                        obj = candidate;
                        break;
                    }
                }

                if (obj != null)
                    break;
            }

            if (obj == null)
                Assert.Inconclusive("none of the sampled landblocks has a static object whose animation sets a turn rate");

            Assert.AreEqual(Vector3.Zero, obj.Omega);

            // the first step plays the first frame
            for (var i = 0; i < 10 && obj.Omega == Vector3.Zero; i++)
            {
                own.CurrentTime += ClientRig.Tick;
                landblock.AnimateStaticObjects();
            }

            Assert.AreEqual(hook.Axis, obj.Omega, $"setup {obj.GetDataId():X8}");

            var start = obj.Position.Frame.Orientation;
            var steps = 0;

            for (var i = 0; i < 120; i++)
            {
                var before = obj.UpdateTime;

                own.CurrentTime += ClientRig.Tick;
                landblock.AnimateStaticObjects();

                if (obj.UpdateTime != before)
                    steps++;
            }

            Assert.IsGreaterThan(30, steps);

            // each step turns the object by the turn rate, however long the step was
            var turn = hook.Axis.Length();
            var expected = Quaternion.Normalize(start * Quaternion.CreateFromAxisAngle(hook.Axis / turn, turn * steps));
            var actual = obj.Position.Frame.Orientation;

            Assert.IsGreaterThan(0.2f, turn * steps, "the object has hardly turned");
            Assert.AreEqual(1.0f, Math.Abs(Quaternion.Dot(expected, actual)), 1e-4f, $"setup {obj.GetDataId():X8} after {steps} steps of {turn}: {actual} and not {expected}");

            Console.WriteLine($"landblock {landblock.Id:X8}, setup {obj.GetDataId():X8}: {steps} steps of {turn} in two seconds");
        }

        [TestMethod]
        public void AServersWorldLeavesTheseHooksAlone()
        {
            var obj = rig.Place(96.0f);

            var server = new PhysicsWorld(DatFiles.Require()) { CurrentTime = rig.Now };
            var serverObj = new PhysicsObj(server);

            serverObj.MakeAnimObject(ClientRig.Human, true);
            serverObj.SetObjectId(0x80070001);
            serverObj.SetMotionTableId(ClientRig.HumanMotionTable);
            serverObj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;
            serverObj.Position.Cell = obj.Position.Cell;

            try
            {
                Assert.IsTrue(serverObj.EnterWorld(new WorldPosition(obj.Position.Cell, obj.Position.Frame)) && serverObj.CurCell != null, "the server's object found no place");

                var state = serverObj.State;

                serverObj.AddAnimHook(Hook(AnimationHookType.Ethereal, 1));
                serverObj.AddAnimHook(Hook(AnimationHookType.NoDraw, 1u));
                serverObj.AddAnimHook(Hook(AnimationHookType.Scale, 2.0f, 0.0f));
                serverObj.AddAnimHook(Hook(AnimationHookType.Scale, 3.0f, 0.5f));
                serverObj.AddAnimHook(Hook(AnimationHookType.SetOmega, 0.0f, 0.0f, 1.5f));

                for (var i = 0; i < 60; i++)
                {
                    server.CurrentTime += ClientRig.Tick * 2;
                    serverObj.UpdateObject();
                }

                Assert.AreEqual(0, serverObj.AnimHooks.Count, "the server's object did not get to its hooks");

                Assert.AreEqual(state, serverObj.State);
                Assert.AreEqual(1.0f, serverObj.Scale);
                Assert.AreEqual(Vector3.Zero, serverObj.Omega);
            }
            finally
            {
                serverObj.DestroyObject();
            }
        }

        // asks an object for what a hook stands for, as a frame of its animation does, and updates it
        private void Ask(PhysicsObj obj, AnimationHook hook)
        {
            told.Clear();

            obj.AddAnimHook(hook);

            Assert.IsTrue(rig.Step(obj, ClientRig.Tick * 2), "the object was not updated");
            Assert.AreEqual(0, obj.AnimHooks.Count, "the object did not get to its hooks");

            Assert.IsFalse(told.Any(toldHook => ReferenceEquals(toldHook, hook)), $"the host was told of a {hook.HookType} hook");
        }

        private static void AssertSize(PhysicsObj obj, float size, float within = 0.0f)
        {
            Assert.AreEqual(size, obj.Scale, within);
            Assert.AreEqual(new Vector3(obj.Scale), obj.PartArray.Scale, "the parts have another size than the object");
        }

        // a hook as the dat has it: its kind, the direction it is played in, and its values
        private static AnimationHook Hook(AnimationHookType kind, params object[] values)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);

            writer.Write((uint)kind);
            writer.Write(0);

            foreach (var value in values)
            {
                switch (value)
                {
                    case int number:
                        writer.Write(number);
                        break;

                    case uint number:
                        writer.Write(number);
                        break;

                    case float number:
                        writer.Write(number);
                        break;

                    default:
                        throw new ArgumentException($"a value of type {value.GetType()}");
                }
            }

            stream.Position = 0;

            var hook = AnimationHook.ReadHook(new BinaryReader(stream));

            Assert.AreEqual(kind, hook.HookType);
            Assert.AreEqual(stream.Length, stream.Position, "the hook has other values than were written");

            return hook;
        }
    }
}
