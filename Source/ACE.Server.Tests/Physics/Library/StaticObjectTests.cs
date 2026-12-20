using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader.FileTypes;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using AnimationHook = global::ACE.DatLoader.Entity.AnimationHook;
using Landblock = global::ACE.Physics.Common.Landblock;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The static objects of a client's world that have an animation or a script of their own: they take their steps when the host asks.<para />
    /// There is nothing to compare with. The code is written from the retail client, and these tests show that it does what that code
    /// is read to do: they cannot show that the reading is right.
    /// </summary>
    [TestClass]
    public class StaticObjectTests
    {
        private const double Start = 830_000_000.0;
        private const double Tick = 1.0 / 60;

        // the three kinds of static objects: what the dat places outdoors, what the terrain grows, what the dat places in an indoor cell
        private enum Where
        {
            Placed,
            Scenery,
            Indoors,
        }

        // landblocks that were found for a question, so that each is looked for once
        private static readonly Dictionary<string, uint> Found = new Dictionary<string, uint>();

        private readonly List<(double Time, PhysicsObj Obj, AnimationHook Hook)> told = new List<(double, PhysicsObj, AnimationHook)>();

        private PhysicsWorld world;

        [TestInitialize]
        public void SetUp()
        {
            // a world of its own: scripts are played for the objects that are made while someone listens
            world = NewWorld(PhysicsRole.Client);

            world.AnimationHookSink = (obj, hook) => told.Add((world.CurrentTime, obj, hook));
        }

        [TestMethod]
        public void AStaticObjectsOwnAnimationPlaysWhenTheHostAsks()
        {
            var landblock = LandblockWith("an animation outdoors", world, Where.Placed, HasAnAnimationOfSeveralFrames);
            var objects = Statics(landblock, Where.Placed).Where(HasAnAnimationOfSeveralFrames).ToList();
            var before = objects.Select(obj => (Frame: obj.PartArray.Sequence.FrameNumber, Time: obj.UpdateTime)).ToList();

            // the frames of the world leave them alone
            for (var i = 0; i < 30; i++)
            {
                world.CurrentTime += Tick;
                world.UpdateObjects();
            }

            for (var i = 0; i < objects.Count; i++)
            {
                Assert.AreEqual(before[i].Frame, objects[i].PartArray.Sequence.FrameNumber, "a static object was stepped by the world");
                Assert.AreEqual(before[i].Time, objects[i].UpdateTime, "a static object was stepped by the world");
            }

            Frames(landblock, 0.5);

            for (var i = 0; i < objects.Count; i++)
                AssertPlayed(objects[i], before[i].Frame, before[i].Time, 0.9);

            Console.WriteLine($"landblock {landblock.Id:X8}: {objects.Count} static objects with an animation of several frames");
        }

        [TestMethod]
        public void AStaticObjectsOwnScriptIsPlayed()
        {
            var landblock = LandblockWith("a script outdoors", world, Where.Placed, obj => PlainScriptOf(obj) != null);
            var objects = Statics(landblock, Where.Placed).Where(obj => PlainScriptOf(obj) != null).ToList();
            var start = world.CurrentTime;

            Assert.AreEqual(0, told.Count, "something was told before the host asked for a step");

            Frames(landblock, objects.Max(obj => Length(PlainScriptOf(obj))) + 0.5);

            foreach (var obj in objects)
            {
                var script = PlainScriptOf(obj);
                var mine = told.Where(entry => ReferenceEquals(entry.Obj, obj) && script.ScriptData.Any(data => ReferenceEquals(data.Hook, entry.Hook))).ToList();

                Assert.AreEqual(script.ScriptData.Count, mine.Count, $"script {script.Id:X8} of setup {obj.GetDataId():X8}");

                for (var i = 0; i < mine.Count; i++)
                {
                    var after = mine[i].Time - (start + script.ScriptData[i].StartTime);

                    Assert.AreSame(script.ScriptData[i].Hook, mine[i].Hook, $"script {script.Id:X8}: hook {i}");
                    Assert.IsTrue(after >= -1e-6 && after <= 0.1, $"script {script.Id:X8}: hook {i} came {after} s after it was due");
                }
            }

            Console.WriteLine($"landblock {landblock.Id:X8}: {objects.Count} static objects with a script");
        }

        [TestMethod]
        public void AStaticObjectWaitsForAThirtiethOfASecondAndDropsMoreThanTwo()
        {
            var landblock = LandblockWith("an animation outdoors", world, Where.Placed, HasAnAnimationOfSeveralFrames);
            var obj = Statics(landblock, Where.Placed).First(HasAnAnimationOfSeveralFrames);
            var sequence = obj.PartArray.Sequence;
            var first = sequence.FrameNumber;
            var start = obj.UpdateTime;

            // too soon: nothing happens, and the time is not lost
            world.CurrentTime = start + 0.02;
            landblock.AnimateStaticObjects();

            Assert.AreEqual(first, sequence.FrameNumber);
            Assert.AreEqual(start, obj.UpdateTime);

            world.CurrentTime = start + 0.05;
            landblock.AnimateStaticObjects();

            Assert.AreEqual(start + 0.05, obj.UpdateTime);
            AssertPlayed(obj, first, start, 0.04);

            // too late: the time is dropped
            first = sequence.FrameNumber;

            world.CurrentTime += 2.5;
            landblock.AnimateStaticObjects();

            Assert.AreEqual(first, sequence.FrameNumber);
            Assert.AreEqual(world.CurrentTime, obj.UpdateTime);

            // up to two seconds are one step
            start = obj.UpdateTime;

            world.CurrentTime += 1.9;
            landblock.AnimateStaticObjects();

            AssertPlayed(obj, first, start, 1.8);
        }

        [TestMethod]
        public void TheHostIsToldWhatAStaticObjectsAnimationAsksFor()
        {
            var landblock = LandblockWith("an animation outdoors", world, Where.Placed, HasAnAnimationOfSeveralFrames);
            var obj = Statics(landblock, Where.Placed).First(HasAnAnimationOfSeveralFrames);

            // what a frame of the animation asks for is noted, and told at the end of the step, each once and in order
            var first = new AnimationHook();
            var second = new AnimationHook();

            obj.AddAnimHook(first);
            obj.AddAnimHook(second);

            Frames(landblock, 0.1);

            var mine = told.Where(entry => ReferenceEquals(entry.Hook, first) || ReferenceEquals(entry.Hook, second)).ToList();

            Assert.AreEqual(2, mine.Count);
            Assert.AreSame(first, mine[0].Hook);
            Assert.AreSame(second, mine[1].Hook);
            Assert.AreSame(obj, mine[0].Obj);
            Assert.AreEqual(0, obj.AnimHooks.Count);
        }

        [TestMethod]
        public void SceneryIsSteppedToo()
        {
            var landblock = LandblockWith("an animation or a script in the scenery", world, Where.Scenery, IsAnimated);
            var objects = Statics(landblock, Where.Scenery).Where(IsAnimated).ToList();
            var before = objects.Select(obj => obj.UpdateTime).ToList();

            Frames(landblock, 0.5);

            // nothing but its own step moves a static object's time on
            for (var i = 0; i < objects.Count; i++)
                Assert.IsGreaterThan(0.4, objects[i].UpdateTime - before[i], $"setup {objects[i].GetDataId():X8} of the scenery took no steps");

            Console.WriteLine($"landblock {landblock.Id:X8}: {objects.Count} objects of the scenery with an animation or a script");
        }

        [TestMethod]
        public void AServersWorldDoesNotStepStaticObjects()
        {
            var id = LandblockWith("an animation outdoors", world, Where.Placed, HasAnAnimationOfSeveralFrames).Id;

            var server = NewWorld(PhysicsRole.Server);
            var landblock = server.GetLandblock(id);
            var objects = Statics(landblock, Where.Placed).Where(HasAnAnimationOfSeveralFrames).ToList();
            var before = objects.Select(obj => (Frame: obj.PartArray.Sequence.FrameNumber, Time: obj.UpdateTime)).ToList();

            Assert.IsGreaterThan(0, objects.Count);

            for (var i = 0; i < 30; i++)
            {
                server.CurrentTime += Tick;
                landblock.AnimateStaticObjects();
            }

            for (var i = 0; i < objects.Count; i++)
            {
                Assert.AreEqual(before[i].Frame, objects[i].PartArray.Sequence.FrameNumber, "a server's world stepped a static object");
                Assert.AreEqual(before[i].Time, objects[i].UpdateTime, "a server's world stepped a static object");
            }
        }

        [TestMethod]
        public void TheStaticObjectsOfAnIndoorCellAreSteppedOnceTheCellIsLoaded()
        {
            var id = LandblockWith("an animation or a script indoors", world, Where.Indoors, IsAnimated).Id;

            // again in a world that has not looked indoors yet
            var fresh = NewWorld(PhysicsRole.Client);
            var landblock = fresh.GetLandblock(id);

            fresh.CurrentTime += 0.1;
            landblock.AnimateStaticObjects();

            var objects = landblock.GetEnvCells().SelectMany(cell => cell.StaticObjects).Where(IsAnimated).ToList();
            var before = objects.Select(obj => (Frame: obj.PartArray.Sequence.FrameNumber, Time: obj.UpdateTime)).ToList();

            Assert.IsGreaterThan(0, objects.Count);

            for (var i = 0; i < 30; i++)
            {
                fresh.CurrentTime += Tick;
                landblock.AnimateStaticObjects();
            }

            // nothing but its own step moves a static object's time on
            for (var i = 0; i < objects.Count; i++)
            {
                Assert.IsGreaterThan(0.4, objects[i].UpdateTime - before[i].Time, $"setup {objects[i].GetDataId():X8} indoors took no steps");

                if (HasAnAnimationOfSeveralFrames(objects[i]))
                    AssertPlayed(objects[i], before[i].Frame, before[i].Time, 0.4);
            }

            Console.WriteLine($"landblock {id:X8}: {objects.Count} static objects indoors with an animation or a script, {objects.Count(HasAnAnimationOfSeveralFrames)} of them with an animation of several frames");
        }

        private static PhysicsWorld NewWorld(PhysicsRole role)
        {
            return new PhysicsWorld(DatFiles.Require(), role) { CurrentTime = Start, UpdateAllParts = true };
        }

        private void Frames(Landblock landblock, double seconds)
        {
            for (var frames = (int)Math.Round(seconds / Tick); frames > 0; frames--)
            {
                world.CurrentTime += Tick;
                landblock.AnimateStaticObjects();
            }
        }

        /// <summary>
        /// The first of the sampled landblocks that has a static object of a kind, loaded in a world.
        /// </summary>
        private static Landblock LandblockWith(string what, PhysicsWorld inWorld, Where where, Func<PhysicsObj, bool> isOfKind)
        {
            lock (Found)
            {
                if (Found.TryGetValue(what, out var known))
                    return inWorld.GetLandblock(known);
            }

            // each landblock is looked at in a world that is thrown away, so that this world holds only the one that is used
            foreach (var sample in Worlds.Samples().Where(s => where == Where.Indoors ? s.Cells > 0 && s.Cells <= 400 : where == Where.Scenery || s.Objects > 0))
            {
                var landblock = NewWorld(PhysicsRole.Client).GetLandblock(sample.Id);

                if (landblock == null || !Statics(landblock, where).Any(isOfKind))
                    continue;

                lock (Found)
                    Found[what] = sample.Id;

                return inWorld.GetLandblock(sample.Id);
            }

            Assert.Inconclusive($"none of the sampled landblocks has a static object with {what}");

            return null;
        }

        private static IEnumerable<PhysicsObj> Statics(Landblock landblock, Where where)
        {
            switch (where)
            {
                case Where.Indoors:
                    return landblock.GetEnvCells().SelectMany(cell => cell.StaticObjects);

                case Where.Scenery:
                    return landblock.Scenery;

                default:
                    return landblock.StaticObjects;
            }
        }

        private static bool IsAnimated(PhysicsObj obj)
        {
            return (obj.State & (PhysicsState.HasDefaultAnim | PhysicsState.HasDefaultScript)) != 0;
        }

        private static bool HasAnAnimationOfSeveralFrames(PhysicsObj obj)
        {
            if ((obj.State & PhysicsState.HasDefaultAnim) == 0 || obj.PartArray.Sequence.CurrAnim == null)
                return false;

            var animation = obj.PartArray.Sequence.CurrAnim.Value;

            return animation.HighFrame - animation.LowFrame >= 3;
        }

        // the script of a static object's setup, when the host is told of all its hooks and it ends
        private PhysicsScript PlainScriptOf(PhysicsObj obj)
        {
            if ((obj.State & PhysicsState.HasDefaultScript) == 0)
                return null;

            var script = world.Data.GetScript(world.Data.PortalDat.ReadFromDat<SetupModel>(obj.GetDataId()).DefaultScript);

            if (script == null || script.ScriptData.Count == 0 || Length(script) > 2.0)
                return null;

            return script.ScriptData.Any(data => data.Hook.HookType is AnimationHookType.DefaultScript or AnimationHookType.DefaultScriptPart or AnimationHookType.CallPES) ? null : script;
        }

        private static double Length(PhysicsScript script)
        {
            return script.ScriptData[script.ScriptData.Count - 1].StartTime;
        }

        // the object's animation went on at thirty frames a second for the time the object took steps for, and its parts are where it has them
        private static void AssertPlayed(PhysicsObj obj, float firstFrame, double firstTime, double atLeast)
        {
            var sequence = obj.PartArray.Sequence;
            var animation = sequence.CurrAnim.Value;
            var frames = animation.HighFrame - animation.LowFrame + 1;
            var elapsed = obj.UpdateTime - firstTime;

            Assert.IsGreaterThan(atLeast, elapsed, $"setup {obj.GetDataId():X8} took no steps");

            // the animation goes round: after its last frame comes its first
            var expected = animation.LowFrame + (firstFrame - animation.LowFrame + 30.0 * elapsed) % frames;

            Assert.AreEqual(expected, sequence.FrameNumber, 0.01, $"setup {obj.GetDataId():X8}, an animation of {frames} frames");

            var animFrame = sequence.GetCurrAnimFrame();

            for (var i = 0; i < Math.Min(obj.PartArray.NumParts, animFrame.Frames.Count); i++)
            {
                var part = WorldFrame.Combine(obj.Position.Frame, animFrame.Frames[i].ToWorldFrame(), obj.PartArray.Scale);

                Assert.AreEqual(part.Origin, obj.PartArray.Parts[i].Pos.Frame.Origin, $"setup {obj.GetDataId():X8}: part {i}");
                Assert.AreEqual(part.Orientation, obj.PartArray.Parts[i].Pos.Frame.Orientation, $"setup {obj.GetDataId():X8}: part {i}");
            }
        }
    }
}
