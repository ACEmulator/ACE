using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.DatLoader.Entity.AnimationHooks;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    public sealed partial class PhysicsData
    {
        private static readonly (float Time, AttackHook AttackHook)[] NoAttackFrames = Array.Empty<(float, AttackHook)>();

        private readonly ConcurrentDictionary<uint, MotionTable> motionTables = new ConcurrentDictionary<uint, MotionTable>();
        private readonly ConcurrentDictionary<uint, float> runSpeeds = new ConcurrentDictionary<uint, float>();
        private readonly ConcurrentDictionary<uint, float> turnSpeeds = new ConcurrentDictionary<uint, float>();

        private readonly ConcurrentDictionary<(uint MotionTableId, MotionStance Stance, MotionCommand Motion), (float Time, AttackHook AttackHook)[]> attackFrames =
            new ConcurrentDictionary<(uint, MotionStance, MotionCommand), (float, AttackHook)[]>();

        public int MotionTableCount => motionTables.Count;

        /// <summary>
        /// The dat's own object, which the dat keeps. An animation the portal dat does not have comes back without frames, and with 0 for its id.
        /// </summary>
        public DatLoader.FileTypes.Animation GetAnimation(uint animationId)
        {
            return PortalDat.ReadFromDat<DatLoader.FileTypes.Animation>(animationId);
        }

        /// <summary>
        /// Whether the portal dat has the animation. <see cref="GetAnimation"/> answers an empty one for an id it does not have.
        /// </summary>
        public bool HasAnimation(uint animationId)
        {
            return PortalDat.AllFiles.ContainsKey(animationId);
        }

        /// <summary>
        /// A script of the portal dat, or null when it has none of that id.
        /// </summary>
        public DatLoader.FileTypes.PhysicsScript GetScript(uint scriptId)
        {
            if (scriptId >> 24 != 0x33 || !PortalDat.AllFiles.ContainsKey(scriptId))
                return null;

            return PortalDat.ReadFromDat<DatLoader.FileTypes.PhysicsScript>(scriptId);
        }

        /// <summary>
        /// A script table of the portal dat, or null when it has none of that id.
        /// </summary>
        public DatLoader.FileTypes.PhysicsScriptTable GetScriptTable(uint scriptTableId)
        {
            if (scriptTableId >> 24 != 0x34 || !PortalDat.AllFiles.ContainsKey(scriptTableId))
                return null;

            return PortalDat.ReadFromDat<DatLoader.FileTypes.PhysicsScriptTable>(scriptTableId);
        }

        /// <summary>
        /// One for each table, over the dat's own. A motion table the portal dat does not have comes back empty, and with 0 for its id.
        /// </summary>
        public MotionTable GetMotionTable(uint motionTableId)
        {
            if (motionTables.TryGetValue(motionTableId, out var motionTable))
                return motionTable;

            return motionTables.GetOrAdd(motionTableId, new MotionTable(PortalDat.ReadFromDat<DatLoader.FileTypes.MotionTable>(motionTableId)));
        }

        /// <summary>
        /// The seconds it takes to go from the stance's default motion to a motion, at a speed.
        /// </summary>
        public float GetAnimationLength(uint motionTableId, MotionStance stance, MotionCommand motion, float speed = 1.0f)
        {
            if (motionTableId == 0)
                return 0;

            var motionTable = GetMotionTable(motionTableId);

            return GetLength(motionTable.FindLink(stance, motionTable.GetDefaultMotion(stance), motion)) / speed;
        }

        /// <summary>
        /// The seconds it takes to go from one motion to another. A change of stance from a motion other than ready goes by way of ready.
        /// </summary>
        public float GetAnimationLength(uint motionTableId, MotionStance stance, MotionCommand currentMotion, MotionCommand motion, float speed = 1.0f)
        {
            if (motionTableId == 0)
                return 0;

            var motionTable = GetMotionTable(motionTableId);

            var animLength = 0.0f;

            if (((uint)motion & (uint)CommandMask.Style) != 0 && currentMotion != MotionCommand.Ready)
            {
                animLength += GetLength(motionTable.FindLink(stance, currentMotion, MotionCommand.Ready)) / speed;
                currentMotion = MotionCommand.Ready;
            }

            animLength += GetLength(motionTable.FindLink(stance, currentMotion, motion)) / speed;
            return animLength;
        }

        /// <summary>
        /// The seconds that one round of a repeating motion takes.
        /// </summary>
        public float GetCycleLength(uint motionTableId, MotionStance stance, MotionCommand motion, float speed = 1.0f)
        {
            if (motionTableId == 0)
                return 0;

            return GetLength(GetMotionTable(motionTableId).FindCycle(stance, motion)) / speed;
        }

        /// <summary>
        /// The attacks in the animations that take an object from a stance's default motion to a motion, each with the part of
        /// the animations that is played before it: 0 at the start, 1 at the end.
        /// </summary>
        public (float Time, AttackHook AttackHook)[] GetAttackFrames(uint motionTableId, MotionStance stance, MotionCommand motion)
        {
            if (motionTableId == 0)
                return NoAttackFrames;

            var key = (motionTableId, stance, motion);

            if (attackFrames.TryGetValue(key, out var frames))
                return frames;

            var motionTable = GetMotionTable(motionTableId);
            var link = motionTable.FindLink(stance, motionTable.GetDefaultMotion(stance), motion);

            if (link == null)
                return attackFrames.GetOrAdd(key, NoAttackFrames);

            var found = new List<(int FrameNum, AttackHook AttackHook)>();
            var totalFrames = 0;

            foreach (var anim in link.Anims)
            {
                // every frame of the animation counts, whatever part of it the motion plays
                var animation = GetAnimation(anim.AnimId);

                foreach (var frame in animation.PartFrames)
                {
                    foreach (var hook in frame.Hooks)
                    {
                        if (hook is AttackHook attackHook)
                            found.Add((totalFrames, attackHook));
                    }

                    totalFrames++;
                }
            }

            frames = found.Count == 0 ? NoAttackFrames : new (float, AttackHook)[found.Count];

            for (var i = 0; i < found.Count; i++)
                frames[i] = ((float)found[i].FrameNum / totalFrames, found[i].AttackHook);

            return attackFrames.GetOrAdd(key, frames);
        }

        /// <summary>
        /// The distance a second that an object of a motion table covers when it runs at speed 1. 0 when the table has no run.
        /// </summary>
        public float GetRunSpeed(uint motionTableId)
        {
            if (runSpeeds.TryGetValue(motionTableId, out var runSpeed))
                return runSpeed;

            var motionData = GetMotionData(motionTableId, (uint)MotionCommand.RunForward);

            if (motionData == null)
                return 0.0f;

            var speed = GetAnimDist(motionData);
            runSpeeds[motionTableId] = speed;
            return speed;
        }

        /// <summary>
        /// The radians a second that an object of a motion table turns at speed 1. 0 when the table has no turn.
        /// </summary>
        public float GetTurnSpeed(uint motionTableId)
        {
            if (turnSpeeds.TryGetValue(motionTableId, out var turnSpeed))
                return turnSpeed;

            var motionData = GetMotionData(motionTableId, (uint)MotionCommand.TurnRight);

            if (motionData == null)
                return 0.0f;

            var speed = Math.Abs(motionData.Omega.Z);
            turnSpeeds[motionTableId] = speed;
            return speed;
        }

        /// <summary>
        /// The cycle of a motion, in a style or else in the table's default style. Null when the table has none.
        /// </summary>
        public MotionData GetMotionData(uint motionTableId, uint motion, uint? currentStyle = null)
        {
            if (motionTableId == 0)
                return null;

            var motionTable = GetMotionTable(motionTableId);

            return motionTable.GetMotionData(motion, currentStyle ?? motionTable.DefaultStyle);
        }

        /// <summary>
        /// The way from standing ready to a motion, in a style or else in the table's default style. Null when the table has none.
        /// </summary>
        public MotionData GetLinkData(uint motionTableId, uint motion, uint? currentStyle = null)
        {
            if (motionTableId == 0)
                return null;

            var motionTable = GetMotionTable(motionTableId);

            return motionTable.GetLinkData(motion, currentStyle ?? motionTable.DefaultStyle);
        }

        /// <summary>
        /// The distance a second that a motion's animations move an object: every position frame of them, at the rate of the first animation.
        /// </summary>
        public float GetAnimDist(MotionData motionData)
        {
            var offset = Vector3.Zero;
            var totalFrames = 0;

            foreach (var anim in motionData.Anims)
            {
                var animation = GetAnimation(anim.AnimId);

                foreach (var frame in animation.PosFrames)
                {
                    offset += frame.Origin;
                    totalFrames++;
                }
            }

            var dist = offset.Length();

            if (dist == 0.0f)
                return 0.0f;

            return dist / totalFrames * motionData.Anims[0].Framerate;
        }

        /// <summary>
        /// Whether the way from standing ready to a motion has a frame that plays the object's default script.
        /// </summary>
        public bool HasDefaultScript(uint motionTableId, uint motion, uint currentStyle)
        {
            var motionData = GetLinkData(motionTableId, motion, currentStyle);

            if (motionData == null)
                return false;

            foreach (var anim in motionData.Anims)
            {
                var animation = GetAnimation(anim.AnimId);

                foreach (var frame in animation.PartFrames)
                {
                    foreach (var hook in frame.Hooks)
                    {
                        if (hook.HookType == AnimationHookType.DefaultScript)
                            return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// The seconds that the animations of a motion take, one after the other. 0 for no motion.
        /// </summary>
        private float GetLength(MotionData motionData)
        {
            var length = 0.0f;

            if (motionData == null)
                return length;

            foreach (var anim in motionData.Anims)
            {
                var highFrame = anim.HighFrame;

                var animation = GetAnimation(anim.AnimId);

                if (anim.HighFrame == -1)
                    highFrame = (int)animation.NumFrames;

                if (highFrame > animation.NumFrames)
                    highFrame = (int)animation.NumFrames;

                var numFrames = highFrame - anim.LowFrame;

                length += numFrames / Math.Abs(anim.Framerate);
            }

            return length;
        }
    }
}
