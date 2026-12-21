using System;
using System.Collections.Generic;

using ACE.DatLoader.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A motion table of the portal dat: for each stance, the animations of its motions and of the ways from one motion to another.<para />
    /// The tables are the dat's own, shared by every object of the kind and never changed. What an object is doing is in
    /// its <see cref="MotionState"/> and its <see cref="Sequence"/>, which the methods here change.
    /// </summary>
    public sealed class MotionTable
    {
        private const uint MotionIdMask = 0xFFFFFF;

        // Far more than modifiers starting one another need. Only a chain without an end gets there.
        private const int MaxReModifyDepth = 32;

        /// <summary>
        /// 0 for a table that the portal dat does not have. Such a table is empty.
        /// </summary>
        public readonly uint Id;

        public readonly uint DefaultStyle;

        /// <summary>
        /// The substate that an object is in when it does nothing, for each style.
        /// </summary>
        public readonly Dictionary<uint, uint> StyleDefaults;

        /// <summary>
        /// The motions that repeat. The key is the style in the high 16 bits and the motion's number in the low 16.
        /// </summary>
        public readonly Dictionary<uint, MotionData> Cycles;

        /// <summary>
        /// The motions that are added to a cycle. The key is as for <see cref="Cycles"/>, or the motion's number alone for any style.
        /// </summary>
        public readonly Dictionary<uint, MotionData> Modifiers;

        /// <summary>
        /// The ways from one motion to another. The outer key is the style and the motion's number to come from, as for <see cref="Cycles"/>.
        /// The inner key is the whole motion to go to.
        /// </summary>
        public readonly Dictionary<uint, Dictionary<uint, MotionData>> Links;

        public MotionTable(DatLoader.FileTypes.MotionTable motionTable)
        {
            Id = motionTable.Id;
            DefaultStyle = motionTable.DefaultStyle;
            StyleDefaults = motionTable.StyleDefaults;
            Cycles = motionTable.Cycles;
            Modifiers = motionTable.Modifiers;
            Links = motionTable.Links;
        }

        /// <summary>
        /// Puts an object in the table's default style and substate, and its sequence at the animation of that.
        /// </summary>
        /// <param name="numAnims">The animations to wait for. Left as it is when the table has no default state.</param>
        public bool SetDefaultState(MotionState state, Sequence sequence, ref uint numAnims)
        {
            if (!StyleDefaults.TryGetValue(DefaultStyle, out var defaultSubstate))
                return false;

            state.ClearModifiers();
            state.ClearActions();

            var cycle = (DefaultStyle << 16) | (defaultSubstate & MotionIdMask);

            if (!Cycles.TryGetValue(cycle, out var motionData))
                return false;

            numAnims = (uint)motionData.Anims.Count - 1;
            state.Style = DefaultStyle;
            state.Substate = defaultSubstate;
            state.SubstateMod = 1.0f;

            sequence.ClearPhysics();
            sequence.ClearAnimations();

            AddMotion(sequence, motionData, state.SubstateMod);
            return true;
        }

        /// <summary>
        /// Starts a motion: a change of style, a new substate, an action or a modifier, by the class bits of <paramref name="motion"/>.
        /// </summary>
        /// <param name="numAnims">The animations that are played before the object is in the motion.</param>
        /// <returns>False when the table has nothing for the motion from the state the object is in.</returns>
        public bool DoObjectMotion(uint motion, MotionState currState, Sequence sequence, float speedMod, out uint numAnims)
        {
            return GetObjectSequence(motion, currState, sequence, speedMod, out numAnims, false);
        }

        /// <summary>
        /// Ends a motion: the substate goes back to the style's default, a modifier is taken off.
        /// </summary>
        public bool StopObjectMotion(uint motion, MotionState currState, Sequence sequence, out uint numAnims)
        {
            return StopSequenceMotion(motion, currState, sequence, out numAnims);
        }

        /// <summary>
        /// Ends every modifier and the substate.
        /// </summary>
        public bool StopObjectCompletely(MotionState currState, Sequence sequence, out uint numAnims)
        {
            var node = currState.Modifiers.First;
            var success = false;

            while (node != null)
            {
                var motion = node.Value;

                if (StopSequenceMotion(motion.Id, currState, sequence, out numAnims))
                    success = true;

                node = currState.Modifiers.First;
            }

            if (!StopSequenceMotion(currState.Substate, currState, sequence, out numAnims))
                return success;
            else
                return true;
        }

        /// <summary>
        /// The way from a substate to a motion, or null when the table has none. With a negative speed on either side it is looked for
        /// the other way around, to be played backwards.
        /// </summary>
        public MotionData GetLink(uint style, uint substate, float substateSpeed, uint motion, float speed)
        {
            if (speed < 0.0f || substateSpeed < 0.0f)
            {
                if (Links.TryGetValue((style << 16) | (motion & MotionIdMask), out var link))
                {
                    if (link.TryGetValue(substate, out var result))
                        return result;
                }

                if (StyleDefaults.TryGetValue(style, out var defaultMotion) && Links.TryGetValue((style << 16) | (substate & MotionIdMask), out var sublink))
                {
                    sublink.TryGetValue(defaultMotion, out var result);
                    return result;
                }
            }
            else
            {
                if (Links.TryGetValue((style << 16) | (substate & MotionIdMask), out var link))
                {
                    if (link.TryGetValue(motion, out var result))
                        return result;
                }

                if (Links.TryGetValue(style << 16, out var sublink))
                {
                    sublink.TryGetValue(motion, out var result);
                    return result;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether a substate may be started from the state an object is in.
        /// </summary>
        public bool IsAllowed(uint motion, MotionData motionData, MotionState state)
        {
            if (motionData == null)
                return false;

            if ((motionData.Bitfield & 2) == 0 || motion == state.Substate)
                return true;

            StyleDefaults.TryGetValue(state.Style, out var defaultSubstate);
            return defaultSubstate == state.Substate;
        }

        /// <summary>
        /// The substate of a style when nothing is done, or <see cref="MotionCommand.Invalid"/> for a style that the table does not have.
        /// </summary>
        public MotionCommand GetDefaultMotion(MotionStance style)
        {
            if (StyleDefaults.TryGetValue((uint)style, out var defaultMotion))
                return (MotionCommand)defaultMotion;

            return MotionCommand.Invalid;
        }

        /// <summary>
        /// The way from one motion to another in a stance, as the lengths of animations are worked out: when the table has none
        /// from that motion, the way from any motion of the stance. Null when it has neither.
        /// </summary>
        public MotionData FindLink(MotionStance stance, MotionCommand currentMotion, MotionCommand motion)
        {
            var motionHash = (uint)stance << 16 | (uint)currentMotion & 0xFFFFF;

            Links.TryGetValue(motionHash, out var link);

            if (link == null)
                return null;

            link.TryGetValue((uint)motion, out var motionData);

            if (motionData == null)
            {
                motionHash = (uint)stance << 16;

                Links.TryGetValue(motionHash, out link);

                if (link == null)
                    return null;

                link.TryGetValue((uint)motion, out motionData);
            }

            return motionData;
        }

        /// <summary>
        /// The motion that repeats while an object in a stance is in a motion, as the lengths of animations are worked out. Null when the table has none.
        /// </summary>
        public MotionData FindCycle(MotionStance stance, MotionCommand motion)
        {
            var key = (uint)stance << 16 | (uint)motion & 0xFFFFF;

            Cycles.TryGetValue(key, out var motionData);
            return motionData;
        }

        /// <summary>
        /// The cycle of a motion in a style, or null.
        /// </summary>
        public MotionData GetMotionData(uint motion, uint style)
        {
            var motionId = motion & MotionIdMask;
            var key = style << 16 | motionId;

            Cycles.TryGetValue(key, out var motionData);
            return motionData;
        }

        /// <summary>
        /// The way from standing ready in a style to a motion, or null.
        /// </summary>
        public MotionData GetLinkData(uint motion, uint style)
        {
            var key = (style << 16) | (uint)MotionCommand.Ready & 0xFFFF;

            Links.TryGetValue(key, out var links);

            if (links == null)
                return null;

            links.TryGetValue(motion, out var motionData);
            return motionData;
        }

        private bool GetObjectSequence(uint motion, MotionState currState, Sequence sequence, float speedMod, out uint numAnims, bool stopModifiers)
        {
            numAnims = 0;

            if (currState.Style == 0 || currState.Substate == 0)
                return false;

            StyleDefaults.TryGetValue(currState.Style, out var substate);

            if (motion == substate && !stopModifiers && (currState.Substate & (uint)CommandMask.Modifier) != 0)
                return true;

            if ((motion & (uint)CommandMask.Style) != 0)
            {
                if (currState.Style == motion)
                    return true;

                MotionData toDefault = null;

                if (substate != currState.Substate)
                    toDefault = GetLink(currState.Style, currState.Substate, currState.SubstateMod, substate, speedMod);

                // the new style's own default substate
                if (StyleDefaults.TryGetValue(motion, out var newSubstate))
                {
                    Cycles.TryGetValue((motion << 16) | (newSubstate & MotionIdMask), out var cycle);

                    if (cycle != null)
                    {
                        if ((cycle.Bitfield & 1) != 0)
                            currState.ClearModifiers();

                        MotionData fromDefaultStyle = null;

                        var link = GetLink(currState.Style, substate, currState.SubstateMod, motion, speedMod);

                        if (link == null && currState.Style != motion)
                        {
                            // by way of the table's default style
                            link = GetLink(currState.Style, substate, 1.0f, DefaultStyle, 1.0f);

                            StyleDefaults.TryGetValue(DefaultStyle, out var defaultStyleSubstate);
                            fromDefaultStyle = GetLink(DefaultStyle, defaultStyleSubstate, 1.0f, motion, 1.0f);
                        }

                        sequence.ClearPhysics();
                        sequence.RemoveCyclicAnims();

                        AddMotion(sequence, toDefault, speedMod);
                        AddMotion(sequence, link, speedMod);
                        AddMotion(sequence, fromDefaultStyle, speedMod);
                        AddMotion(sequence, cycle, speedMod);

                        currState.Substate = newSubstate;
                        currState.Style = motion;
                        currState.SubstateMod = speedMod;

                        ReModify(sequence, currState);

                        numAnims = (uint)((toDefault != null ? toDefault.Anims.Count : 0) + (link != null ? link.Anims.Count : 0) +
                            (fromDefaultStyle != null ? fromDefaultStyle.Anims.Count : 0) + cycle.Anims.Count - 1);

                        return true;
                    }
                }
            }

            if ((motion & (uint)CommandMask.SubState) != 0)
            {
                var motionId = motion & MotionIdMask;

                Cycles.TryGetValue(currState.Style << 16 | motionId, out var cycle);

                if (cycle == null)
                    Cycles.TryGetValue(DefaultStyle << 16 | motionId, out cycle);

                if (cycle != null)
                {
                    if (IsAllowed(motion, cycle, currState))
                    {
                        if (motion == currState.Substate && sequence.HasAnims() && Math.Sign(speedMod) == Math.Sign(currState.SubstateMod))
                        {
                            // the same substate at another speed
                            ChangeCycleSpeed(sequence, currState.SubstateMod, speedMod);
                            SubtractMotion(sequence, cycle, currState.SubstateMod);
                            CombineMotion(sequence, cycle, speedMod);
                            currState.SubstateMod = speedMod;
                            return true;
                        }

                        if ((cycle.Bitfield & 1) != 0)
                            currState.ClearModifiers();

                        MotionData fromDefault = null;

                        var link = GetLink(currState.Style, currState.Substate, currState.SubstateMod, motion, speedMod);

                        if (link == null || Math.Sign(speedMod) != Math.Sign(currState.SubstateMod))
                        {
                            // by way of the style's default substate
                            StyleDefaults.TryGetValue(currState.Style, out var defaultMotion);
                            link = GetLink(currState.Style, currState.Substate, currState.SubstateMod, defaultMotion, 1.0f);
                            fromDefault = GetLink(currState.Style, defaultMotion, 1.0f, motion, speedMod);
                        }

                        sequence.ClearPhysics();
                        sequence.RemoveCyclicAnims();

                        if (fromDefault != null)
                        {
                            AddMotion(sequence, link, currState.SubstateMod);
                            AddMotion(sequence, fromDefault, speedMod);
                        }
                        else
                        {
                            var newSpeedMod = speedMod;

                            if (currState.SubstateMod < 0.0f && speedMod > 0.0f)
                                newSpeedMod *= -1.0f;

                            AddMotion(sequence, link, newSpeedMod);
                        }

                        AddMotion(sequence, cycle, speedMod);

                        if (currState.Substate != motion && (currState.Substate & (uint)CommandMask.Modifier) != 0)
                        {
                            StyleDefaults.TryGetValue(currState.Style, out var defaultMotion);

                            if (defaultMotion != motion)
                                currState.AddModifierNoCheck(currState.Substate, currState.SubstateMod);
                        }

                        currState.SubstateMod = speedMod;
                        currState.Substate = motion;

                        ReModify(sequence, currState);

                        numAnims = (uint)(cycle.Anims.Count + (link == null ? 0 : link.Anims.Count) +
                            (fromDefault == null ? 0 : fromDefault.Anims.Count) - 1);

                        return true;
                    }
                }
            }

            if ((motion & (uint)CommandMask.Action) != 0)
            {
                var cycleKey = (currState.Style << 16) | (currState.Substate & MotionIdMask);

                Cycles.TryGetValue(cycleKey, out var cycle);

                if (cycle != null)
                {
                    var link = GetLink(currState.Style, currState.Substate, currState.SubstateMod, motion, speedMod);

                    if (link != null)
                    {
                        currState.AddAction(motion, speedMod);

                        sequence.ClearPhysics();
                        sequence.RemoveCyclicAnims();

                        AddMotion(sequence, link, speedMod);
                        AddMotion(sequence, cycle, currState.SubstateMod);

                        ReModify(sequence, currState);

                        numAnims = (uint)link.Anims.Count;
                        return true;
                    }
                    else
                    {
                        // by way of the style's default substate, and back
                        StyleDefaults.TryGetValue(currState.Style, out substate);

                        var toDefault = GetLink(currState.Style, currState.Substate, currState.SubstateMod, substate, 1.0f);

                        if (toDefault != null)
                        {
                            link = GetLink(currState.Style, substate, 1.0f, motion, speedMod);

                            if (link != null)
                            {
                                var fromDefault = GetLink(currState.Style, substate, 1.0f, currState.Substate, currState.SubstateMod);

                                currState.AddAction(motion, speedMod);

                                sequence.ClearPhysics();
                                sequence.RemoveCyclicAnims();

                                AddMotion(sequence, toDefault, 1.0f);
                                AddMotion(sequence, link, speedMod);
                                AddMotion(sequence, fromDefault, 1.0f);
                                AddMotion(sequence, cycle, currState.SubstateMod);

                                ReModify(sequence, currState);

                                // the way back counts as many animations as the way to the default, whatever it has
                                numAnims = (uint)(toDefault.Anims.Count + link.Anims.Count + (fromDefault == null ? 0 : toDefault.Anims.Count));
                                return true;
                            }
                        }
                    }
                }
            }

            if ((motion & (uint)CommandMask.Modifier) != 0)
            {
                var styleKey = currState.Style << 16;

                Cycles.TryGetValue(styleKey | (currState.Substate & MotionIdMask), out var cycle);

                if (cycle != null && (cycle.Bitfield & 1) == 0)
                {
                    Modifiers.TryGetValue(styleKey | (motion & MotionIdMask), out var modifier);

                    if (modifier == null)
                        Modifiers.TryGetValue(motion & MotionIdMask, out modifier);

                    if (modifier != null)
                    {
                        if (!currState.AddModifier(motion, speedMod))
                        {
                            StopSequenceMotion(motion, currState, sequence, out numAnims);

                            if (!currState.AddModifier(motion, speedMod))
                                return false;
                        }

                        CombineMotion(sequence, modifier, speedMod);
                        return true;
                    }
                }
            }

            return false;
        }

        private bool StopSequenceMotion(uint motion, MotionState currState, Sequence sequence, out uint numAnims)
        {
            numAnims = 0;

            if ((motion & (uint)CommandMask.SubState) != 0 && currState.Substate == motion)
            {
                StyleDefaults.TryGetValue(currState.Style, out var defaultSubstate);
                GetObjectSequence(defaultSubstate, currState, sequence, 1.0f, out numAnims, true);
                return true;
            }

            if ((motion & (uint)CommandMask.Modifier) == 0)
                return false;

            var modifier = currState.Modifiers.First;

            while (modifier != null)
            {
                if (modifier.Value.Id == motion)
                {
                    var key = (currState.Style << 16) | (motion & MotionIdMask);

                    Modifiers.TryGetValue(key, out var motionData);

                    if (motionData == null)
                        Modifiers.TryGetValue(motion & MotionIdMask, out motionData);

                    if (motionData == null)
                        return false;

                    SubtractMotion(sequence, motionData, modifier.Value.SpeedMod);
                    currState.RemoveModifier(modifier);
                    return true;
                }

                modifier = modifier.Next;
            }

            return false;
        }

        /// <summary>
        /// Takes the modifiers off and starts each again, so that they act on the sequence as it is now.
        /// </summary>
        private void ReModify(Sequence sequence, MotionState state)
        {
            // In a motion table where two motions are each both a cycle and a modifier, such as turning and sidestepping, each puts the other back on the
            // list when it is started, and neither ever ends. Retail's loop has no guard either (CMotionTable::re_modify).
            if (state.ReModifyDepth >= MaxReModifyDepth)
            {
                state.ReModifyIsEndless = true;
                return;
            }

            state.ReModifyDepth++;

            // As many times as there are modifiers now. Starting one again can add to the list, and it is the first of the list that is taken each time.
            for (var count = state.Modifiers.Count; count > 0 && !state.ReModifyIsEndless; count--)
            {
                var speedMod = state.Modifiers.First.Value.SpeedMod;
                var motion = state.Modifiers.First.Value.Id;

                state.RemoveModifier(state.Modifiers.First);

                GetObjectSequence(motion, state, sequence, speedMod, out _, false);
            }

            if (--state.ReModifyDepth == 0)
                state.ReModifyIsEndless = false;
        }

        private static void AddMotion(Sequence sequence, MotionData motionData, float speed)
        {
            if (motionData == null)
                return;

            sequence.SetVelocity(motionData.Velocity * speed);
            sequence.SetOmega(motionData.Omega * speed);

            for (var i = 0; i < motionData.Anims.Count; i++)
                sequence.AppendAnimation(new AnimData(motionData.Anims[i], speed));
        }

        private static void CombineMotion(Sequence sequence, MotionData motionData, float speed)
        {
            if (motionData == null)
                return;

            sequence.CombinePhysics(motionData.Velocity * speed, motionData.Omega * speed);
        }

        private static void SubtractMotion(Sequence sequence, MotionData motionData, float speed)
        {
            if (motionData == null)
                return;

            sequence.SubtractPhysics(motionData.Velocity * speed, motionData.Omega * speed);
        }

        private static void ChangeCycleSpeed(Sequence sequence, float substateMod, float speedMod)
        {
            if (Math.Abs(substateMod) > PhysicsGlobals.Epsilon)
                sequence.MultiplyCyclicAnimationFramerate(speedMod / substateMod);
            else if (Math.Abs(speedMod) < PhysicsGlobals.Epsilon)
                sequence.MultiplyCyclicAnimationFramerate(0);
        }
    }
}
