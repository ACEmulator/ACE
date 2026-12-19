using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using OldAnimData = global::ACE.Server.Physics.Animation.AnimData;
using OldAnimation = global::ACE.Server.Physics.Animation.Animation;
using OldAnimSequenceNode = global::ACE.Server.Physics.Animation.AnimSequenceNode;
using OldFrame = global::ACE.Server.Physics.Animation.AFrame;
using OldMotionState = global::ACE.Server.Physics.Animation.MotionState;
using OldMotionTable = global::ACE.Server.Physics.Animation.MotionTable;
using OldMotionTableManager = global::ACE.Server.Physics.Animation.MotionTableManager;
using OldMovementParameters = global::ACE.Server.Physics.Animation.MovementParameters;
using OldMovementStruct = global::ACE.Server.Physics.Animation.MovementStruct;
using OldPhysicsObj = global::ACE.Server.Physics.PhysicsObj;
using OldSequence = global::ACE.Server.Physics.Animation.Sequence;
using AnimData = global::ACE.Physics.Common.AnimData;
using MotionState = global::ACE.Physics.Common.MotionState;
using MotionTable = global::ACE.Physics.Common.MotionTable;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using Sequence = global::ACE.Physics.Common.Sequence;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library's motion tables and sequences against those of ACE.Server's physics, for every motion table and animation
    /// in the portal dat: the same frames read from the dat's objects, and the same state after each of the same calls.
    /// </summary>
    [TestClass]
    public class AnimationTests
    {
        private const int StepsPerTable = 400;
        private const int LinkQueriesPerTable = 150;
        private const int HelperQueriesPerTable = 40;

        /// <summary>
        /// The most animations that one update may play through. The server's physics calls itself once for each, and a call with a
        /// speed or a time without bound would run out of stack.
        /// </summary>
        private const double MaxPassesPerUpdate = 200;

        /// <summary>
        /// The most animations that the pending motions may wait for when all are ended one by one. A cycle without an animation would
        /// wait for 4,294,967,295. No table of the dat has one.
        /// </summary>
        private const ulong MaxAnimationsToEnd = 100_000;

        private static readonly float[] AwkwardSpeeds = { 0f, -0f, 0.0002f, 0.00019f, -0.00021f, 1e-8f, 1e8f, -1e8f, float.NaN, 100f };

        private static readonly float[] AwkwardQuantums = { -0f, 0.0002f, 0.00019f, 1e-8f, 1e8f, -1e8f, float.NaN, 2f, 1f / 30f };

        private static readonly Dictionary<uint, uint> MotionsByNumber = MakeMotionsByNumber();

        [TestMethod]
        public void EveryAnimation_ReadsAsTheServers()
        {
            var data = DatFiles.Require();
            var inputs = new Inputs(31);

            var animations = 0;
            var withPosFrames = 0;
            var partFrames = 0L;
            var parts = 0L;
            var hooks = 0L;
            var nodes = 0;

            foreach (var id in Ids(data, 0x03))
            {
                var dat = ReadUncached<DatLoader.FileTypes.Animation>(data, id);

                // The library plays the dat's own animation, as the server's physics does but for the position frames, which that copies.
                // So what is compared is every frame as each side reads it.
                var expected = new OldAnimation(dat);
                var whole = new AnimSequenceNode(dat, new AnimData(id, 0, -1, 30f));
                var what = $"animation {id:X8}";

                animations++;

                Assert.AreSame(dat, whole.Anim, what);
                SameBits.Assert(expected.PosFrames.Count, dat.PosFrames.Count, what + " position frames");

                for (var i = 0; i < dat.PosFrames.Count; i++)
                    SameBits.Assert(expected.PosFrames[i], whole.GetPosFrame(i), $"{what} position frame {i}");

                for (var i = 0; i < dat.PartFrames.Count; i++)
                {
                    if (i < dat.NumFrames)
                        Assert.AreSame(expected.PartFrames[i], whole.GetPartFrame(i), $"{what} part frame {i}");

                    // each part where it is read: the server's physics makes its frame of the dat's, the library a WorldFrame
                    var frames = dat.PartFrames[i].Frames;

                    for (var part = 0; part < frames.Count; part++)
                        SameBits.Assert(new OldFrame(frames[part]), frames[part].ToWorldFrame(), $"{what} part frame {i} part {part}");

                    parts += frames.Count;
                    hooks += dat.PartFrames[i].Hooks.Count;
                }

                if (dat.PosFrames.Count > 0)
                    withPosFrames++;

                partFrames += dat.PartFrames.Count;

                // The frames that a sequence would play of it, asked for in ways that fit the animation and in ways that do not.
                // The server's node takes its animation from the dat's cache, and so does the library's here.
                if (animations % 8 != 0)
                    continue;

                var cached = data.GetAnimation(id);

                Assert.AreSame(data.PortalDat.ReadFromDat<DatLoader.FileTypes.Animation>(id), cached, what + " from the dat's cache");

                for (var n = 0; n < 6; n++)
                {
                    var low = PickFrame(inputs, dat.NumFrames);
                    var high = PickFrame(inputs, dat.NumFrames);
                    var framerate = PickSpeed(inputs) * 30f;

                    var oldNode = new OldAnimSequenceNode(new OldAnimData { AnimID = id, LowFrame = low, HighFrame = high, Framerate = framerate });
                    var node = new AnimSequenceNode(cached, new AnimData(id, low, high, framerate));
                    var whatNode = $"{what} frames {low} to {high} at {framerate}";

                    nodes++;

                    AssertSame(oldNode, node, whatNode);

                    foreach (var frame in new[] { -1, 0, 1, low, high, (int)dat.NumFrames - 1, (int)dat.NumFrames, inputs.Int(50) })
                    {
                        SameBits.Assert(oldNode.get_pos_frame(frame), node.GetPosFrame(frame), $"{whatNode} GetPosFrame({frame})");
                        Assert.AreSame(oldNode.get_part_frame(frame), node.GetPartFrame(frame), $"{whatNode} GetPartFrame({frame})");
                    }

                    var multiplier = PickSpeed(inputs);

                    oldNode.multiply_framerate(multiplier);
                    node.MultiplyFramerate(multiplier);

                    AssertSame(oldNode, node, $"{whatNode} times {multiplier}");
                }
            }

            // an animation that the portal dat does not have
            SameBits.Assert(0u, data.GetAnimation(0x03FFFFFF).Id, "the id of an animation that does not exist");
            SameBits.Assert(0u, data.GetAnimation(0x03FFFFFF).NumFrames, "the frames of an animation that does not exist");

            Console.WriteLine($"{animations} animations, {withPosFrames} with position frames; {partFrames} part frames holding {parts} frames of a part and {hooks} hooks");
            Console.WriteLine($"{nodes} sequence nodes made of them and compared");

            Assert.IsGreaterThan(1000, animations);
        }

        [TestMethod]
        public void EveryMotionTable_ReadsAsTheServers()
        {
            var data = DatFiles.Require();
            var inputs = new Inputs(32);

            var tables = 0;
            var motions = 0;
            var anims = 0;
            var backwards = 0;
            var withoutAnims = 0;

            foreach (var id in Ids(data, 0x09))
            {
                var expected = OldMotionTable.Get(id);
                var actual = data.GetMotionTable(id);
                var what = $"motion table {id:X8}";

                tables++;

                Assert.AreSame(data.GetMotionTable(id), actual, what + " from the cache");

                // both read the dat's own tables
                SameBits.Assert(expected.ID, actual.Id, what + " id");
                SameBits.Assert(expected.DefaultStyle, actual.DefaultStyle, what + " default style");
                Assert.AreSame(expected.StyleDefaults, actual.StyleDefaults, what + " style defaults");
                Assert.AreSame(expected.Cycles, actual.Cycles, what + " cycles");
                Assert.AreSame(expected.Modifiers, actual.Modifiers, what + " modifiers");
                Assert.AreSame(expected.Links, actual.Links, what + " links");

                foreach (var motionData in actual.Cycles.Values.Concat(actual.Modifiers.Values).Concat(actual.Links.Values.SelectMany(l => l.Values)))
                {
                    motions++;
                    anims += motionData.Anims.Count;

                    if (motionData.Anims.Count == 0)
                        withoutAnims++;

                    // each animation as it is given to a sequence, at a speed
                    foreach (var anim in motionData.Anims)
                    {
                        var speed = PickSpeed(inputs);
                        var oldAnimData = new OldAnimData(anim, speed);
                        var animData = new AnimData(anim, speed);

                        SameBits.Assert(oldAnimData.AnimID, animData.AnimId, what + " animation id");
                        SameBits.Assert(oldAnimData.LowFrame, animData.LowFrame, what + " low frame");
                        SameBits.Assert(oldAnimData.HighFrame, animData.HighFrame, what + " high frame");
                        SameBits.Assert(oldAnimData.Framerate, animData.Framerate, $"{what} framerate of {anim.Framerate} at {speed}");

                        if (anim.Framerate < 0)
                            backwards++;
                    }
                }
            }

            // a table that the portal dat does not have
            SameBits.Assert(OldMotionTable.Get(0x09FFFFFF).ID, data.GetMotionTable(0x09FFFFFF).Id, "the id of a motion table that does not exist");
            SameBits.Assert(0, data.GetMotionTable(0x09FFFFFF).Cycles.Count, "the cycles of a motion table that does not exist");

            Console.WriteLine($"{tables} motion tables, {motions} motions in them, {withoutAnims} of those without an animation; {anims} animations to play, {backwards} at a negative framerate");

            Assert.IsGreaterThan(100, tables);
        }

        [TestMethod]
        public void EveryMotionTable_LinksAndAllowsAsTheServers()
        {
            var data = DatFiles.Require();

            var tables = 0;
            var queries = 0;
            var found = 0;

            foreach (var id in Ids(data, 0x09))
            {
                var inputs = new Inputs(unchecked((int)id) ^ 32);
                var names = new Motions(data.PortalDat.ReadFromDat<DatLoader.FileTypes.MotionTable>(id));

                var expected = OldMotionTable.Get(id);
                var actual = data.GetMotionTable(id);

                tables++;

                for (var q = 0; q < LinkQueriesPerTable; q++)
                {
                    var style = inputs.Chance(8) ? names.Any(inputs) : names.Style(inputs);
                    var substate = names.Any(inputs);
                    var motion = names.Any(inputs);

                    // two of three times a link that the table has, and half of those the other way around, as it is looked for at a negative speed
                    if (!inputs.Chance(3) && names.Link(inputs, out var linkStyle, out var from, out var to))
                    {
                        style = linkStyle;
                        substate = inputs.Chance(2) ? from : to;
                        motion = substate == from ? to : from;
                    }

                    var substateSpeed = PickSpeed(inputs);
                    var speed = PickSpeed(inputs);
                    var what = $"motion table {id:X8} GetLink({style:X8}, {substate:X8}, {substateSpeed}, {motion:X8}, {speed})";

                    var oldLink = expected.get_link(style, substate, substateSpeed, motion, speed);
                    var link = actual.GetLink(style, substate, substateSpeed, motion, speed);

                    queries++;

                    Assert.AreSame(oldLink, link, what);

                    if (link != null)
                        found++;

                    // whether a cycle may be started from a state
                    var oldState = new OldMotionState { Style = style, Substate = substate };
                    var state = new MotionState { Style = style, Substate = substate };

                    expected.Cycles.TryGetValue(style << 16 | (motion & 0xFFFFFF), out var oldCycle);
                    actual.Cycles.TryGetValue(style << 16 | (motion & 0xFFFFFF), out var cycle);

                    SameBits.Assert(expected.is_allowed(motion, oldCycle, oldState), actual.IsAllowed(motion, cycle, state), $"motion table {id:X8} IsAllowed({motion:X8}) in {style:X8} {substate:X8}");
                }
            }

            Console.WriteLine($"{tables} motion tables, {queries} links asked for, {found} found");

            Assert.IsGreaterThan(1000, found);
        }

        [TestMethod]
        public void EveryMotionTable_AnswersTheHelpersAsTheServers()
        {
            var data = DatFiles.Require();

            var tables = 0;
            var queries = 0;
            var lengths = 0;
            var attacks = 0;
            var scripts = 0;
            var runners = 0;
            var turners = 0;

            foreach (var id in Ids(data, 0x09).Append(0u).Append(0x09FFFFFFu))
            {
                var inputs = new Inputs(unchecked((int)id) ^ 33);

                // table 0 is no table, and is not read: the dat's cache would keep it as a motion table for whatever reads file 0 next
                var names = new Motions(id == 0 ? new DatLoader.FileTypes.MotionTable() : data.PortalDat.ReadFromDat<DatLoader.FileTypes.MotionTable>(id));
                var what = $"motion table {id:X8}";

                tables++;

                // twice: the second answer comes from the cache
                for (var n = 0; n < 2; n++)
                {
                    SameBits.Assert(OldMotionTable.GetRunSpeed(id), data.GetRunSpeed(id), what + " GetRunSpeed");
                    SameBits.Assert(OldMotionTable.GetTurnSpeed(id), data.GetTurnSpeed(id), what + " GetTurnSpeed");
                }

                if (data.GetRunSpeed(id) != 0)
                    runners++;

                if (data.GetTurnSpeed(id) != 0)
                    turners++;

                for (var q = 0; q < HelperQueriesPerTable; q++)
                {
                    var style = inputs.Chance(8) ? names.Any(inputs) : names.Style(inputs);
                    var motion = names.Any(inputs);
                    var current = inputs.Chance(3) ? (uint)MotionCommand.Ready : names.Any(inputs);

                    // mostly a link or a cycle that the table has
                    var pick = inputs.Int(4);

                    if (pick < 2 && names.Link(inputs, out var linkStyle, out var from, out var to))
                    {
                        style = linkStyle;
                        current = from;
                        motion = to;
                    }
                    else if (pick == 2)
                        motion = names.CycleOf(inputs, style);

                    var stance = (MotionStance)style;
                    var speed = PickSpeed(inputs);
                    var whatQuery = $"{what} stance {style:X8} motion {motion:X8}";

                    queries++;

                    var length = data.GetAnimationLength(id, stance, (MotionCommand)motion, speed);

                    SameBits.Assert(OldMotionTable.GetAnimationLength(id, stance, (MotionCommand)motion, speed), length, $"{whatQuery} GetAnimationLength at {speed}");
                    SameBits.Assert(OldMotionTable.GetAnimationLength(id, stance, (MotionCommand)motion), data.GetAnimationLength(id, stance, (MotionCommand)motion), whatQuery + " GetAnimationLength");

                    SameBits.Assert(
                        OldMotionTable.GetAnimationLength(id, stance, (MotionCommand)current, (MotionCommand)motion, speed),
                        data.GetAnimationLength(id, stance, (MotionCommand)current, (MotionCommand)motion, speed), $"{whatQuery} GetAnimationLength from {current:X8} at {speed}");

                    SameBits.Assert(OldMotionTable.GetCycleLength(id, stance, (MotionCommand)motion, speed), data.GetCycleLength(id, stance, (MotionCommand)motion, speed), $"{whatQuery} GetCycleLength at {speed}");

                    if (length > 0 && !float.IsInfinity(length))
                        lengths++;

                    var oldAttackFrames = OldMotionTable.GetAttackFrames(id, stance, (MotionCommand)motion);
                    var attackFrames = data.GetAttackFrames(id, stance, (MotionCommand)motion);

                    SameBits.Assert(oldAttackFrames.Count, attackFrames.Length, whatQuery + " GetAttackFrames");

                    for (var i = 0; i < attackFrames.Length; i++)
                    {
                        SameBits.Assert(oldAttackFrames[i].time, attackFrames[i].Time, $"{whatQuery} GetAttackFrames {i} time");
                        Assert.AreSame(oldAttackFrames[i].attackHook, attackFrames[i].AttackHook, $"{whatQuery} GetAttackFrames {i} hook");
                    }

                    attacks += attackFrames.Length;

                    // with a style and without one, which is with the table's default style
                    var currentStyle = inputs.Chance(2) ? style : (uint?)null;

                    var oldMotionData = OldMotionTable.GetMotionData(id, motion, currentStyle);
                    var motionData = data.GetMotionData(id, motion, currentStyle);

                    Assert.AreSame(oldMotionData, motionData, whatQuery + " GetMotionData");

                    if (motionData != null)
                        SameBits.Assert(OldMotionTable.GetAnimDist(oldMotionData), data.GetAnimDist(motionData), whatQuery + " GetAnimDist");

                    var oldLinkData = OldMotionTable.GetLinkData(id, motion, currentStyle);
                    var linkData = data.GetLinkData(id, motion, currentStyle);

                    Assert.AreSame(oldLinkData, linkData, whatQuery + " GetLinkData");

                    if (linkData != null)
                        SameBits.Assert(OldMotionTable.GetAnimDist(oldLinkData), data.GetAnimDist(linkData), whatQuery + " GetAnimDist of a link");

                    var hasScript = data.HasDefaultScript(id, motion, style);

                    SameBits.Assert(OldMotionTable.HasDefaultScript(id, motion, style), hasScript, whatQuery + " HasDefaultScript");

                    if (hasScript)
                        scripts++;
                }
            }

            Console.WriteLine($"{tables} motion tables, {queries} stances and motions asked about: {lengths} with a length, {attacks} attack frames, {scripts} with a default script");
            Console.WriteLine($"{runners} tables with a run speed, {turners} with a turn speed");

            Assert.IsGreaterThan(1000, lengths);
            Assert.IsGreaterThan(10, attacks);
        }

        [TestMethod]
        public void Sequence_PlaysAnimationsAsTheServers()
        {
            var data = DatFiles.Require();
            var inputs = new Inputs(34);

            // an animation that the portal dat does not have
            const uint missing = 0x03FFFFFF;

            var all = Ids(data, 0x03).ToArray();
            var pool = Enumerable.Range(0, 300).Select(i => all[(long)i * all.Length / 300]).Append(missing).ToArray();

            var counts = new Counts();
            var missingAppends = 0;

            for (var scenario = 0; scenario < 1500; scenario++)
            {
                var rig = new Rig(data, 0, counts) { What = $"sequence scenario {scenario}" };
                var steps = 10 + inputs.Int(60);

                for (var step = 0; step < steps; step++)
                {
                    var roll = inputs.Int(100);

                    if (roll < 30)
                    {
                        var id = pool[inputs.Int(pool.Length)];
                        var frames = data.PortalDat.ReadFromDat<DatLoader.FileTypes.Animation>(id).NumFrames;
                        var lowFrame = PickFrame(inputs, frames);
                        var highFrame = PickFrame(inputs, frames);
                        var framerate = PickSpeed(inputs) * 30f;

                        if (id != missing)
                            rig.Append(id, lowFrame, highFrame, framerate);
                        else
                        {
                            rig.AppendMissing(id, lowFrame, highFrame, framerate);
                            missingAppends++;
                        }
                    }
                    else if (roll < 70)
                        rig.Update(PickQuantum(inputs), PickOffset(inputs));
                    else if (roll < 75)
                        rig.RemoveCyclicAnims();
                    else if (roll < 80)
                        rig.RemoveLinkAnimations((uint)inputs.Int(4));
                    else if (roll < 83)
                        rig.RemoveAllLinkAnimations();
                    else if (roll < 85)
                        rig.ClearAnimations();
                    else if (roll < 86)
                        rig.Clear();
                    else if (roll < 91)
                        rig.SetPhysics(inputs.Vector(-5, 5), inputs.Vector(-3, 3), inputs.Int(3));
                    else if (roll < 96)
                        rig.MultiplyCyclicAnimationFramerate(WithSign(PickSpeed(inputs), negative: false));
                    else
                    {
                        var id = pool[inputs.Int(pool.Length)];
                        var dat = data.PortalDat.ReadFromDat<DatLoader.FileTypes.Animation>(id);

                        if (dat.PartFrames.Count > 0)
                            rig.SetPlacementFrame(dat.PartFrames[inputs.Int(dat.PartFrames.Count)], inputs.Int(200));
                    }
                }

                // A negative multiplier comes last: it leaves the low frame above the high one, and an update after it may not end.
                // A motion table never asks for one.
                rig.MultiplyCyclicAnimationFramerate(WithSign(PickSpeed(inputs), negative: true));
            }

            Console.WriteLine($"1500 scenarios, {missingAppends} times an animation that the dat does not have. {counts}");

            Assert.IsGreaterThan(1000, counts.AnimationsDone);
            Assert.IsGreaterThan(10, missingAppends);
        }

        [TestMethod]
        public void EveryMotionTable_PlaysAsTheServers()
        {
            var data = DatFiles.Require();

            var tables = 0;
            var counts = new Counts();

            foreach (var id in Ids(data, 0x09).Append(0x09FFFFFFu))
            {
                var inputs = new Inputs(unchecked((int)id) ^ 35);
                var dat = data.PortalDat.ReadFromDat<DatLoader.FileTypes.MotionTable>(id);
                var names = new Motions(dat);
                var rig = new Rig(data, id, counts);

                tables++;

                rig.What = $"motion table {id:X8} at the start";
                rig.InitializeState();

                for (var step = 0; step < StepsPerTable; step++)
                {
                    rig.What = $"motion table {id:X8} step {step}";

                    var roll = inputs.Int(100);

                    if (roll < 34)
                    {
                        var motion = PickMotion(inputs, names, dat, rig.Manager.State);

                        if (names.WouldNotReturn(motion, rig.Manager.State))
                            counts.SkippedForTheStack++;
                        else
                            rig.PerformMovement(MovementType.InterpretedCommand, motion, PickSpeed(inputs));
                    }
                    else if (roll < 44)
                    {
                        var state = rig.Manager.State;
                        var pick = inputs.Int(10);

                        var motion = pick < 5 ? state.Substate : pick < 8 && state.Modifiers.Count > 0 ? state.Modifiers.ElementAt(inputs.Int(state.Modifiers.Count)).Id : names.Any(inputs);

                        if (names.WouldNotReturn(motion, state))
                            counts.SkippedForTheStack++;
                        else
                            rig.PerformMovement(MovementType.StopInterpretedCommand, motion, PickSpeed(inputs));
                    }
                    else if (roll < 48)
                    {
                        if (names.WouldNotReturn(0, rig.Manager.State))
                            counts.SkippedForTheStack++;
                        else if (names.WouldStopForever(rig.Manager.State))
                            counts.SkippedForTheLoop++;
                        else
                            rig.PerformMovement(MovementType.StopCompletely, 0, 1.0f);
                    }
                    else if (roll < 84)
                        rig.Update(PickQuantum(inputs), PickOffset(inputs));
                    else if (roll < 89)
                        rig.CheckForCompletedMotions();
                    else if (roll < 92)
                        rig.AnimationDone(inputs.Chance(2));
                    else if (roll < 94)
                        rig.EnterOrExitWorld(inputs.Chance(2));
                    else if (roll < 95)
                        rig.InitializeState();
                    else if (roll < 97)
                        rig.RemoveAllLinkAnimations();
                    else if (roll < 98)
                        rig.ClearAnimations();
                    else if (roll < 99)
                        rig.PerformMovement((MovementType)inputs.Int(10), names.Any(inputs), PickSpeed(inputs), names);
                    else
                    {
                        // as an object's default animation is set
                        var anims = dat.Cycles.Values.SelectMany(c => c.Anims).ToArray();

                        if (anims.Length > 0)
                            rig.Append(anims[inputs.Int(anims.Length)].AnimId, 0, int.MaxValue, inputs.Chance(2) ? 0f : 30f);
                    }
                }
            }

            Console.WriteLine($"{tables} motion tables, {StepsPerTable} steps each. {counts}");

            Assert.IsGreaterThan(100, tables);
            Assert.IsGreaterThan(10_000, counts.MotionsStarted);
            Assert.IsGreaterThan(10_000, counts.AnimationsDone);
        }

        /// <summary>
        /// A manager without a motion table and one without an object to tell answer as the server's do.
        /// </summary>
        [TestMethod]
        public void MotionTableManager_WithoutATableOrAnObject_AnswersAsTheServers()
        {
            var data = DatFiles.Require();

            var oldManager = new OldMotionTableManager();
            var manager = new MotionTableManager(data);
            var oldSequence = new OldSequence();
            var sequence = new Sequence(data);

            SameBits.Assert(oldManager.GetMotionTableID(0), manager.GetMotionTableId(), "the table id of a manager without a table");

            SameBits.Assert(
                (uint)oldManager.PerformMovement(new OldMovementStruct(MovementType.InterpretedCommand, (uint)MotionCommand.Ready, new OldMovementParameters()), oldSequence),
                (uint)manager.PerformMovement(MovementType.InterpretedCommand, (uint)MotionCommand.Ready, 1.0f, sequence), "PerformMovement without a table");

            oldManager.initialize_state(oldSequence);
            manager.InitializeState(sequence);

            SameBits.Assert(oldManager.PendingAnimations.Count, manager.PendingAnimations.Count, "the queue after InitializeState without a table");
            SameBits.Assert(oldManager.PendingAnimations.First.Value.NumAnims, manager.PendingAnimations.First.Value.NumAnims, "the wait after InitializeState without a table");

            // there is a motion to end and nothing to tell it to
            Assert.ThrowsExactly<NullReferenceException>(() => oldManager.CheckForCompletedMotions());
            Assert.ThrowsExactly<NullReferenceException>(() => manager.CheckForCompletedMotions());

            var first = Ids(data, 0x09).First();

            oldManager.SetMotionTableID(first);
            manager.SetMotionTableId(first);

            SameBits.Assert(oldManager.GetMotionTableID(0), manager.GetMotionTableId(), "the table id of a manager");
            SameBits.Assert(first, manager.GetMotionTableId(), "the table id that was set");
        }

        private static IEnumerable<uint> Ids(PhysicsData data, uint type)
        {
            return data.PortalDat.AllFiles.Keys.Where(k => k >> 24 == type).OrderBy(k => k);
        }

        /// <summary>
        /// Reads a file without leaving it in the dat's cache: all the animations of the portal dat are a lot to keep.
        /// </summary>
        private static T ReadUncached<T>(PhysicsData data, uint id) where T : DatLoader.FileTypes.FileType, new()
        {
            var file = new T();

            using (var stream = new System.IO.MemoryStream(data.PortalDat.GetReaderForFile(id).Buffer))
            using (var reader = new System.IO.BinaryReader(stream))
                file.Unpack(reader);

            return file;
        }

        private static Dictionary<uint, uint> MakeMotionsByNumber()
        {
            var motions = new Dictionary<uint, uint>();

            foreach (var motion in Enum.GetValues<MotionCommand>())
                motions.TryAdd((uint)motion & 0xFFFF, (uint)motion);

            return motions;
        }

        private static float PickSpeed(Inputs inputs)
        {
            var roll = inputs.Int(100);

            if (roll < 50)
                return 1.0f;

            if (roll < 72)
                return inputs.Plain(0.2f, 3f);

            if (roll < 88)
                return -inputs.Plain(0.2f, 3f);

            return AwkwardSpeeds[inputs.Int(AwkwardSpeeds.Length)];
        }

        /// <summary>
        /// The speed with the sign asked for, and NaN as it is. Math.Abs would clear the sign bit of NaN, and where two NaN of unlike
        /// sign are multiplied, the order in which the JIT compiler takes them decides the sign of the result: the same statement
        /// of the server's physics and of the library then gave different bits, in some runs and not in others.
        /// </summary>
        private static float WithSign(float speed, bool negative)
        {
            if (negative)
                return speed > 0f ? -speed : speed;

            return speed < 0f ? -speed : speed;
        }

        /// <summary>
        /// Zero, a time much shorter than a frame, the time of a few frames, and a time longer than most animations; a part of them negative.
        /// </summary>
        private static float PickQuantum(Inputs inputs)
        {
            var roll = inputs.Int(100);

            if (roll < 8)
                return 0f;

            if (roll >= 94)
                return AwkwardQuantums[inputs.Int(AwkwardQuantums.Length)];

            var quantum = roll < 18 ? inputs.Plain(1e-6f, 1e-4f) : roll < 64 ? inputs.Plain(0.005f, 0.12f) : inputs.Plain(0.5f, 30f);

            return inputs.Chance(6) ? -quantum : quantum;
        }

        /// <summary>
        /// The frame that an update moves: none, an upright one, now and then an awkward one.
        /// </summary>
        private static WorldFrame PickOffset(Inputs inputs)
        {
            var roll = inputs.Int(10);

            if (roll < 4)
                return WorldFrame.Identity;

            if (roll < 9)
                return new WorldFrame(inputs.PlainVector(-50, 250), inputs.Upright());

            return inputs.Frame();
        }

        /// <summary>
        /// A frame number to ask an animation for: in it, at its ends, past them, and the numbers that stand for "to the end".
        /// </summary>
        private static int PickFrame(Inputs inputs, uint numFrames)
        {
            switch (inputs.Int(12))
            {
                case 0:
                    return -1;
                case 1:
                    return int.MaxValue;
                case 2:
                    return (int)numFrames;
                case 3:
                    return (int)numFrames - 1;
                case 4:
                    return -inputs.Int(5);
                case 5:
                    return (int)numFrames + inputs.Int(5);
                case 6:
                case 7:
                    return 0;
                default:
                    return inputs.Int((int)Math.Max(numFrames, 1));
            }
        }

        /// <summary>
        /// Mostly a motion that the table has something for in the state the object is in, so that most motions start.
        /// </summary>
        private static uint PickMotion(Inputs inputs, Motions names, DatLoader.FileTypes.MotionTable dat, MotionState state)
        {
            var roll = inputs.Int(10);

            if (roll < 4 && dat.Links.TryGetValue((state.Style << 16) | (state.Substate & 0xFFFFFF), out var links) && links.Count > 0)
                return links.Keys.ElementAt(inputs.Int(links.Count));

            if (roll < 6)
                return names.CycleOf(inputs, state.Style);

            if (roll < 7)
                return names.Modifier(inputs);

            if (roll < 8)
                return names.Style(inputs);

            return names.Any(inputs);
        }

        private static void AssertSame(OldAnimSequenceNode expected, AnimSequenceNode actual, string what)
        {
            SameBits.Assert(expected.Anim.ID, actual.Anim.Id, what + " animation");
            SameBits.Assert(expected.Framerate, actual.Framerate, what + " framerate");
            SameBits.Assert(expected.LowFrame, actual.LowFrame, what + " low frame");
            SameBits.Assert(expected.HighFrame, actual.HighFrame, what + " high frame");
            SameBits.Assert(expected.get_starting_frame(), actual.GetStartingFrame(), what + " starting frame");
            SameBits.Assert(expected.get_ending_frame(), actual.GetEndingFrame(), what + " ending frame");
        }

        private static int IndexOf<T>(LinkedList<T> list, LinkedListNode<T> node)
        {
            if (node == null)
                return -1;

            var index = 0;

            for (var n = list.First; n != null; n = n.Next, index++)
            {
                if (n == node)
                    return index;
            }

            return -2;
        }

        /// <summary>
        /// What the calls of a test did, for its last line: a test that compared little says so.
        /// </summary>
        private sealed class Counts
        {
            public int Calls;
            public int MotionsStarted;
            public int MotionsRefused;
            public int MotionsStopped;
            public int Updates;
            public int UpdatesShortened;
            public int UpdatesPlayedBackwards;
            public int AnimationsDone;
            public int Hooks;
            public int MotionsDone;
            public int MostModifiers;
            public int MostPending;
            public int MostAnimations;
            public int WithModifiers;
            public int WithActions;
            public int SkippedForTheStack;
            public int SkippedForTheLoop;
            public int SkippedForTheWait;
            public readonly SortedDictionary<string, int> Thrown = new SortedDictionary<string, int>();

            public override string ToString()
            {
                var thrown = Thrown.Count == 0 ? "none" : string.Join(", ", Thrown.Select(t => $"{t.Value} {t.Key}"));

                return $"{Calls} calls compared: {MotionsStarted} motions started, {MotionsRefused} refused, {MotionsStopped} stops; " +
                    $"{Updates} updates ({UpdatesShortened} with the time cut short, {UpdatesPlayedBackwards} with a negative time or framerate), " +
                    $"{AnimationsDone} animations played to their end, {Hooks} other hooks, {MotionsDone} motions done. " +
                    $"After {WithModifiers} calls there were modifiers (at most {MostModifiers}), after {WithActions} actions; at most {MostPending} motions pending and {MostAnimations} animations in a sequence. " +
                    $"Exceptions that both sides threw: {thrown}. " +
                    $"Calls left out because the server's physics might not return from them: {SkippedForTheStack} that could recurse without end, " +
                    $"{SkippedForTheLoop} that could loop without end, {SkippedForTheWait} that would end 4 billion animations one by one.";
            }
        }

        /// <summary>
        /// The motions that a motion table names, with their class bits, to ask it for.
        /// </summary>
        private sealed class Motions
        {
            private readonly DatLoader.FileTypes.MotionTable dat;
            private readonly uint[] styles;
            private readonly uint[] any;
            private readonly uint[] modifiers;
            private readonly (uint From, uint To)[] links;
            private readonly Dictionary<uint, uint[]> cyclesByStyle = new Dictionary<uint, uint[]>();
            private readonly HashSet<uint> switching = new HashSet<uint>();

            public Motions(DatLoader.FileTypes.MotionTable dat)
            {
                this.dat = dat;

                styles = dat.StyleDefaults.Keys.OrderBy(k => k).DefaultIfEmpty(0x8000003Du).ToArray();

                var all = new SortedSet<uint> { 0, 0xFFFFFFFF, (uint)MotionCommand.Ready, (uint)MotionCommand.TurnRight, (uint)MotionCommand.Jump, 0x8000003D, 0x10000050, 0x30000001 };

                all.UnionWith(dat.StyleDefaults.Keys);
                all.UnionWith(dat.StyleDefaults.Values);
                all.UnionWith(dat.Cycles.Keys.Select(k => Whole(k, CommandMask.SubState)));
                all.UnionWith(dat.Modifiers.Keys.Select(k => Whole(k, CommandMask.Modifier)));
                all.UnionWith(dat.Links.Keys.Select(k => Whole(k, CommandMask.SubState)));
                all.UnionWith(dat.Links.Values.SelectMany(l => l.Keys));

                any = all.ToArray();
                modifiers = dat.Modifiers.Keys.Select(k => Whole(k, CommandMask.Modifier)).Distinct().OrderBy(k => k).DefaultIfEmpty((uint)MotionCommand.TurnRight).ToArray();

                links = dat.Links.SelectMany(l => l.Value.Keys.Select(to => (l.Key, to))).OrderBy(l => l).ToArray();

                foreach (var group in dat.Cycles.Keys.GroupBy(k => k >> 16))
                    cyclesByStyle[group.Key] = group.Select(k => Whole(k, CommandMask.SubState)).OrderBy(k => k).ToArray();

                // A motion that is a substate and a modifier at once, with a cycle that may be started from any substate. See WouldNotReturn.
                foreach (var motion in any)
                {
                    if ((motion & (uint)CommandMask.SubState) == 0 || (motion & (uint)CommandMask.Modifier) == 0)
                        continue;

                    if (dat.Cycles.Any(c => (c.Key & 0xFFFF) == (motion & 0xFFFF) && (c.Value.Bitfield & 2) == 0))
                        switching.Add(motion);
                }
            }

            public uint Any(Inputs inputs)
            {
                return any[inputs.Int(any.Length)];
            }

            public uint Style(Inputs inputs)
            {
                return styles[inputs.Int(styles.Length)];
            }

            public uint Modifier(Inputs inputs)
            {
                return modifiers[inputs.Int(modifiers.Length)];
            }

            /// <summary>
            /// One of the table's links: a style, the motion it starts from and the motion it leads to. False for a table without links.
            /// </summary>
            public bool Link(Inputs inputs, out uint style, out uint from, out uint to)
            {
                style = from = to = 0;

                if (links.Length == 0)
                    return false;

                var link = links[inputs.Int(links.Length)];

                style = 0x80000000 | (link.From >> 16);
                from = Whole(link.From, CommandMask.SubState);
                to = link.To;
                return true;
            }

            public uint CycleOf(Inputs inputs, uint style)
            {
                if (cyclesByStyle.TryGetValue(style & 0xFFFF, out var cycles))
                    return cycles[inputs.Int(cycles.Length)];

                return Any(inputs);
            }

            /// <summary>
            /// The server's physics starts the modifiers of a state again after a change of substate. A modifier that is also a substate
            /// with a cycle is started as a substate then, which makes the substate before it a modifier, which is started again in turn:
            /// two such motions in one state take turns until the stack is used up. Motion tables 090001A9, 090001FE, 0900020F and 09000230
            /// have such a pair in one style (turn right, then sidestep right or turn left). The library gives such a chain up
            /// (<see cref="MotionTableTests"/>), but the server's physics does not return, so a call that could come to that is not made.
            /// The check is wider than the fault: it does not look at the style.
            /// </summary>
            public bool WouldNotReturn(uint motion, MotionState state)
            {
                var inPlay = new HashSet<uint>(dat.StyleDefaults.Values) { motion, state.Substate };

                foreach (var modifier in state.Modifiers)
                    inPlay.Add(modifier.Id);

                return inPlay.Count(switching.Contains) >= 2;
            }

            /// <summary>
            /// The server's physics stops a state completely by stopping its first modifier until there is none. A modifier that the
            /// table has nothing for in the style of the state is never taken off, and one that is the substate as well is taken off only
            /// when the style's default substate can be started. No table of the dat was seen to loop; the check keeps a test with
            /// other inputs from hanging, and is wider than the fault.
            /// </summary>
            public bool WouldStopForever(MotionState state)
            {
                foreach (var modifier in state.Modifiers)
                {
                    if (modifier.Id == state.Substate)
                        return true;

                    if (!dat.Modifiers.ContainsKey((state.Style << 16) | (modifier.Id & 0xFFFFFF)) && !dat.Modifiers.ContainsKey(modifier.Id & 0xFFFFFF))
                        return true;
                }

                return false;
            }

            private static uint Whole(uint key, CommandMask kind)
            {
                return MotionsByNumber.TryGetValue(key & 0xFFFF, out var motion) ? motion : (uint)kind | (key & 0xFFFF);
            }
        }

        /// <summary>
        /// An object's animation state on both sides: a sequence, a motion table manager and the object that they tell.
        /// Each method makes the same call on both and compares everything that the call can have changed.
        /// </summary>
        private sealed class Rig
        {
            private readonly Counts counts;

            private readonly OldPhysicsObj oldObj;
            private readonly OldSequence oldSequence;
            private readonly OldMotionTableManager oldManager;

            private readonly PhysicsObj obj;
            private readonly RecordingWeenie weenie = new RecordingWeenie();
            private readonly Sequence sequence;

            public readonly MotionTableManager Manager;

            public string What;

            /// <param name="motionTableId">0 for a sequence alone.</param>
            public Rig(PhysicsData data, uint motionTableId, Counts counts)
            {
                this.counts = counts;

                // the server's object comes with a weenie that cannot be told anything; the library's is told, and the test listens
                oldObj = new OldPhysicsObj { WeenieObj = null };
                oldSequence = new OldSequence();
                oldSequence.SetObject(oldObj);
                oldManager = new OldMotionTableManager(motionTableId);
                oldManager.SetPhysicsObject(oldObj);

                obj = NewPhysicsObj(data, weenie);
                sequence = new Sequence(data);
                sequence.SetObject(obj);
                Manager = new MotionTableManager(data, motionTableId);
                Manager.SetPhysicsObject(obj);
            }

            public void InitializeState()
            {
                Call("InitializeState", () => oldManager.initialize_state(oldSequence), () => Manager.InitializeState(sequence));
                Compare();
            }

            /// <param name="names">Given for a call that may be of any type, to leave out the ones that would not return.</param>
            public void PerformMovement(MovementType type, uint motion, float speed, Motions names = null)
            {
                if (names != null && names.WouldNotReturn(motion, Manager.State))
                {
                    counts.SkippedForTheStack++;
                    return;
                }

                if (names != null && names.WouldStopForever(Manager.State))
                {
                    counts.SkippedForTheLoop++;
                    return;
                }

                var oldResult = WeenieError.None;
                var result = WeenieError.None;

                Call(
                    type.ToString(),
                    () => oldResult = oldManager.PerformMovement(new OldMovementStruct(type, motion, new OldMovementParameters { Speed = speed }), oldSequence),
                    () => result = Manager.PerformMovement(type, motion, speed, sequence));

                SameBits.Assert((uint)oldResult, (uint)result, $"{What} PerformMovement({type}, {motion:X8}, {speed})");

                if (type == MovementType.InterpretedCommand && result == WeenieError.None)
                    counts.MotionsStarted++;
                else if (result == WeenieError.None)
                    counts.MotionsStopped++;
                else
                    counts.MotionsRefused++;

                Compare();
            }

            public void Update(float quantum, WorldFrame frame)
            {
                // see MaxPassesPerUpdate
                var fastest = 0.0;
                var backwards = false;

                foreach (var node in sequence.AnimList)
                {
                    var rate = Math.Abs((double)node.Framerate) / Math.Max(1.0, (double)node.HighFrame - node.LowFrame + 1);

                    if (rate > fastest)
                        fastest = rate;

                    if (node.Framerate * quantum < 0)
                        backwards = true;
                }

                if (backwards)
                    counts.UpdatesPlayedBackwards++;

                if (Math.Abs(quantum) * fastest > MaxPassesPerUpdate)
                {
                    quantum = (float)(Math.Sign(quantum) * MaxPassesPerUpdate / fastest);
                    counts.UpdatesShortened++;
                }

                var oldFrame = Inputs.Old(frame);

                Call("Update", () => oldSequence.Update(quantum, ref oldFrame), () => sequence.Update(quantum, ref frame));

                counts.Updates++;

                SameBits.Assert(oldFrame, frame, $"{What} Update({quantum})'s frame");
                Compare();

                // as the object does after its update: an animation that was played to its end is told to the manager
                var done = obj.AnimHooks.Count(h => h.HookType == AnimationHookType.AnimationDone);

                counts.AnimationsDone += done;
                counts.Hooks += obj.AnimHooks.Count - done;

                oldObj.AnimHooks.Clear();
                obj.AnimHooks.Clear();

                for (var i = 0; i < done; i++)
                    AnimationDone(true);
            }

            public void AnimationDone(bool success)
            {
                var pending = oldManager.PendingAnimations.Select(p => p.Motion).ToArray();

                Call("AnimationDone", () => oldManager.AnimationDone(success), () => Manager.AnimationDone(success));
                CompareMotionsDone(pending, success);
                Compare();
            }

            public void CheckForCompletedMotions()
            {
                var pending = oldManager.PendingAnimations.Select(p => p.Motion).ToArray();

                Call("UseTime", () => oldManager.UseTime(), () => Manager.UseTime());
                CompareMotionsDone(pending, true);
                Compare();
            }

            public void EnterOrExitWorld(bool enter)
            {
                // see MaxAnimationsToEnd
                var toEnd = 0UL;

                foreach (var pending in Manager.PendingAnimations)
                    toEnd += pending.NumAnims;

                if (toEnd > MaxAnimationsToEnd)
                {
                    counts.SkippedForTheWait++;
                    return;
                }

                var motions = oldManager.PendingAnimations.Select(p => p.Motion).ToArray();

                if (enter)
                    Call("HandleEnterWorld", () => oldManager.HandleEnterWorld(oldSequence), () => Manager.HandleEnterWorld(sequence));
                else
                    Call("HandleExitWorld", () => oldManager.HandleExitWorld(), () => Manager.HandleExitWorld());

                CompareMotionsDone(motions, false);
                Compare();
            }

            public void Append(uint animId, int lowFrame, int highFrame, float framerate)
            {
                Call(
                    "AppendAnimation",
                    () => oldSequence.append_animation(new OldAnimData { AnimID = animId, LowFrame = lowFrame, HighFrame = highFrame, Framerate = framerate }),
                    () => sequence.AppendAnimation(new AnimData(animId, lowFrame, highFrame, framerate)));
                Compare();
            }

            /// <summary>
            /// An animation that the portal dat does not have. The library adds nothing, as retail does, where the server's physics adds
            /// an empty one. So the server's side is not given it, and the two have to be the same after it as before.
            /// </summary>
            public void AppendMissing(uint animId, int lowFrame, int highFrame, float framerate)
            {
                sequence.AppendAnimation(new AnimData(animId, lowFrame, highFrame, framerate));
                Compare();
            }

            public void RemoveCyclicAnims()
            {
                Call("RemoveCyclicAnims", () => oldSequence.remove_cyclic_anims(), () => sequence.RemoveCyclicAnims());
                Compare();
            }

            public void RemoveLinkAnimations(uint amount)
            {
                Call("RemoveLinkAnimations", () => oldSequence.remove_link_animations(amount), () => sequence.RemoveLinkAnimations(amount));
                Compare();
            }

            public void RemoveAllLinkAnimations()
            {
                Call("RemoveAllLinkAnimations", () => oldSequence.remove_all_link_animations(), () => sequence.RemoveAllLinkAnimations());
                Compare();
            }

            public void ClearAnimations()
            {
                Call("ClearAnimations", () => oldSequence.clear_animations(), () => sequence.ClearAnimations());
                Compare();
            }

            public void Clear()
            {
                Call("Clear", () => oldSequence.Clear(), () => sequence.Clear());
                Compare();
            }

            public void MultiplyCyclicAnimationFramerate(float rate)
            {
                Call("MultiplyCyclicAnimationFramerate", () => oldSequence.multiply_cyclic_animation_framerate(rate), () => sequence.MultiplyCyclicAnimationFramerate(rate));
                Compare();
            }

            public void SetPhysics(Vector3 velocity, Vector3 omega, int how)
            {
                switch (how)
                {
                    case 0:
                        Call("SetVelocity", () => { oldSequence.SetVelocity(velocity); oldSequence.SetOmega(omega); }, () => { sequence.SetVelocity(velocity); sequence.SetOmega(omega); });
                        break;
                    case 1:
                        Call("CombinePhysics", () => oldSequence.CombinePhysics(velocity, omega), () => sequence.CombinePhysics(velocity, omega));
                        break;
                    default:
                        Call("SubtractPhysics", () => oldSequence.subtract_physics(velocity, omega), () => sequence.SubtractPhysics(velocity, omega));
                        break;
                }

                Compare();
            }

            public void SetPlacementFrame(DatLoader.Entity.AnimationFrame frame, int id)
            {
                Call("SetPlacementFrame", () => oldSequence.SetPlacementFrame(frame, id), () => sequence.SetPlacementFrame(frame, id));
                Compare();
            }

            /// <summary>
            /// Both sides make the call. One that throws on one side has to throw the same on the other, and the states are compared as they were left.
            /// </summary>
            private void Call(string name, Action old, Action current)
            {
                Exception oldError = null;
                Exception error = null;

                try
                {
                    old();
                }
                catch (Exception e)
                {
                    oldError = e;
                }

                try
                {
                    current();
                }
                catch (Exception e)
                {
                    error = e;
                }

                counts.Calls++;

                if (oldError?.GetType() != error?.GetType())
                    throw new AssertFailedException($"{What} {name}: the server's physics threw {oldError?.GetType().Name ?? "nothing"}, the library {error?.GetType().Name ?? "nothing"}: {error ?? oldError}");

                if (error != null)
                {
                    var key = $"{error.GetType().Name} from {name}";

                    counts.Thrown.TryGetValue(key, out var thrown);
                    counts.Thrown[key] = thrown + 1;
                }
            }

            /// <summary>
            /// The library tells its weenie of each motion that is done. The server's side of the test has no weenie to tell, so what
            /// is expected is what left the server's queue: the entries at its head.
            /// </summary>
            private void CompareMotionsDone(uint[] pendingBefore, bool success)
            {
                var done = pendingBefore.Length - oldManager.PendingAnimations.Count;

                SameBits.Assert(done, weenie.MotionsDone.Count, What + " motions done");

                for (var i = 0; i < done; i++)
                {
                    SameBits.Assert(pendingBefore[i], weenie.MotionsDone[i].Motion, $"{What} motion done {i}");
                    SameBits.Assert(success, weenie.MotionsDone[i].Success, $"{What} motion done {i} success");
                }

                counts.MotionsDone += done;
                weenie.MotionsDone.Clear();
            }

            private void Compare()
            {
                SameBits.Assert(0, weenie.MotionsDone.Count, What + " motions done by a call that ends none");

                // the sequence
                SameBits.Assert(oldSequence.AnimList.Count, sequence.AnimList.Count, What + " animations in the sequence");

                var oldNode = oldSequence.AnimList.First;
                var index = 0;

                for (var node = sequence.AnimList.First; node != null; node = node.Next, oldNode = oldNode.Next, index++)
                    AssertSame(oldNode.Value, node.Value, $"{What} animation {index} of the sequence");

                SameBits.Assert(IndexOf(oldSequence.AnimList, oldSequence.CurrAnim), IndexOf(sequence.AnimList, sequence.CurrAnim), What + " current animation");
                SameBits.Assert(IndexOf(oldSequence.AnimList, oldSequence.FirstCyclic), IndexOf(sequence.AnimList, sequence.FirstCyclic), What + " first cyclic animation");
                SameBits.Assert(oldSequence.FrameNumber, sequence.FrameNumber, What + " frame number");
                SameBits.Assert(oldSequence.get_curr_frame_number(), sequence.GetCurrFrameNumber(), What + " GetCurrFrameNumber");
                SameBits.Assert(oldSequence.Velocity, sequence.Velocity, What + " velocity");
                SameBits.Assert(oldSequence.Omega, sequence.Omega, What + " omega");
                SameBits.Assert(oldSequence.HasAnims(), sequence.HasAnims(), What + " HasAnims");
                SameBits.Assert(oldSequence.is_first_cyclic(), sequence.IsFirstCyclic(), What + " IsFirstCyclic");
                SameBits.Assert(oldSequence.is_idle_anim(), sequence.IsIdleAnim(), What + " IsIdleAnim");
                SameBits.Assert(oldSequence.PlacementFrameID, sequence.PlacementFrameId, What + " placement frame id");
                Assert.AreSame(oldSequence.GetCurrAnimFrame(), sequence.GetCurrAnimFrame(), What + " GetCurrAnimFrame");

                // the hooks that the object was given
                SameBits.Assert(oldObj.AnimHooks.Count, obj.AnimHooks.Count, What + " hooks");

                for (var i = 0; i < obj.AnimHooks.Count; i++)
                    Assert.AreSame(oldObj.AnimHooks[i], obj.AnimHooks[i], $"{What} hook {i}");

                // the motion state
                var oldState = oldManager.State;
                var state = Manager.State;

                SameBits.Assert(oldState.Style, state.Style, What + " style");
                SameBits.Assert(oldState.Substate, state.Substate, What + " substate");
                SameBits.Assert(oldState.SubstateMod, state.SubstateMod, What + " substate speed");
                SameBits.Assert(oldState.Modifiers.Count, state.Modifiers.Count, What + " modifiers");
                SameBits.Assert(oldState.Actions.Count, state.Actions.Count, What + " actions");

                var oldModifier = oldState.Modifiers.First;
                index = 0;

                for (var modifier = state.Modifiers.First; modifier != null; modifier = modifier.Next, oldModifier = oldModifier.Next, index++)
                {
                    SameBits.Assert(oldModifier.Value.ID, modifier.Value.Id, $"{What} modifier {index}");
                    SameBits.Assert(oldModifier.Value.SpeedMod, modifier.Value.SpeedMod, $"{What} modifier {index} speed");
                }

                var oldAction = oldState.Actions.First;
                index = 0;

                for (var action = state.Actions.First; action != null; action = action.Next, oldAction = oldAction.Next, index++)
                {
                    SameBits.Assert(oldAction.Value.ID, action.Value.Id, $"{What} action {index}");
                    SameBits.Assert(oldAction.Value.SpeedMod, action.Value.SpeedMod, $"{What} action {index} speed");
                }

                // the motions that the manager waits for
                SameBits.Assert(oldManager.AnimationCounter, Manager.AnimationCounter, What + " animation counter");
                SameBits.Assert(oldManager.PendingAnimations.Count, Manager.PendingAnimations.Count, What + " pending motions");

                var oldPending = oldManager.PendingAnimations.First;
                index = 0;

                for (var pending = Manager.PendingAnimations.First; pending != null; pending = pending.Next, oldPending = oldPending.Next, index++)
                {
                    SameBits.Assert(oldPending.Value.Motion, pending.Value.Motion, $"{What} pending motion {index}");
                    SameBits.Assert(oldPending.Value.NumAnims, pending.Value.NumAnims, $"{What} pending motion {index} animations");
                }

                counts.MostModifiers = Math.Max(counts.MostModifiers, state.Modifiers.Count);
                counts.MostPending = Math.Max(counts.MostPending, Manager.PendingAnimations.Count);
                counts.MostAnimations = Math.Max(counts.MostAnimations, sequence.AnimList.Count);

                if (state.Modifiers.Count > 0)
                    counts.WithModifiers++;

                if (state.Actions.Count > 0)
                    counts.WithActions++;
            }
        }

        // The two below are all that the tests know of how the library's object and its weenie are made.

        private static PhysicsObj NewPhysicsObj(PhysicsData data, WeenieObject weenie)
        {
            var obj = new PhysicsObj(new PhysicsWorld(data));

            obj.SetWeenieObj(weenie);
            return obj;
        }

        private sealed class RecordingWeenie : WeenieObject
        {
            public readonly List<(uint Motion, bool Success)> MotionsDone = new List<(uint, bool)>();

            public override void OnMotionDone(uint motion, bool success)
            {
                MotionsDone.Add((motion, success));
            }
        }
    }
}
