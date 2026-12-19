using System;
using System.Collections.Generic;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The animations that an object plays, one after the other, and where in them it is.<para />
    /// The list ends with the animation that repeats. The ones before it are links: each is played once, on the way to it.
    /// </summary>
    public sealed class Sequence
    {
        // The animation that a player stands still in, for each combat stance. Atlatl and thrown weapon share theirs.
        private static readonly HashSet<uint> PlayerIdleAnims = new HashSet<uint>
        {
            0x03000001, // NonCombat
            0x0300049E, // AtlatlCombat, ThrownWeaponCombat
            0x0300045A, // BowCombat
            0x03000474, // CrossbowCombat
            0x03000CA8, // DualWieldCombat
            0x03000448, // HandCombat
            0x0300076C, // Magic
            0x0300043D, // SwordCombat
            0x03000426, // SwordShieldCombat
            0x030008DF, // ThrownShieldCombat
            0x03000B05, // TwoHandedSwordCombat
        };

        private readonly PhysicsData data;

        public readonly LinkedList<AnimSequenceNode> AnimList = new LinkedList<AnimSequenceNode>();

        /// <summary>
        /// The animation that repeats: the last one of the list.
        /// </summary>
        public LinkedListNode<AnimSequenceNode> FirstCyclic;

        public LinkedListNode<AnimSequenceNode> CurrAnim;

        /// <summary>
        /// The whole part is the frame of the current animation, the rest how far into that frame.
        /// </summary>
        public float FrameNumber;

        /// <summary>
        /// Movement of the object while the animations play, in the object's own space, a second.
        /// </summary>
        public Vector3 Velocity;

        public Vector3 Omega;

        /// <summary>
        /// The object that is told of the hooks in the frames that are played. Without one, they are passed over.
        /// </summary>
        public PhysicsObj HookObj;

        /// <summary>
        /// The parts of an object that plays no animation: a placement of its setup, the dat's own object.
        /// </summary>
        public AnimationFrame PlacementFrame;

        public int PlacementFrameId;

        public Sequence(PhysicsData data)
        {
            this.data = data;
        }

        public bool IsIdleAnim()
        {
            return CurrAnim == null || PlayerIdleAnims.Contains(CurrAnim.Value.Anim.Id);
        }

        public bool IsFirstCyclic()
        {
            return CurrAnim == null || CurrAnim == FirstCyclic;
        }

        public void Clear()
        {
            ClearAnimations();
            ClearPhysics();

            PlacementFrame = null;
            PlacementFrameId = 0;
        }

        public void CombinePhysics(Vector3 velocity, Vector3 omega)
        {
            Velocity += velocity;
            Omega += omega;
        }

        public void SubtractPhysics(Vector3 velocity, Vector3 omega)
        {
            Velocity -= velocity;
            Omega -= omega;
        }

        public void ClearPhysics()
        {
            Velocity = Vector3.Zero;
            Omega = Vector3.Zero;
        }

        public void SetVelocity(Vector3 velocity)
        {
            Velocity = velocity;
        }

        public void SetOmega(Vector3 omega)
        {
            Omega = omega;
        }

        public void SetObject(PhysicsObj obj)
        {
            HookObj = obj;
        }

        public void SetPlacementFrame(AnimationFrame frame, int id)
        {
            PlacementFrame = frame;
            PlacementFrameId = id;
        }

        /// <summary>
        /// The parts as they are now: in the current frame of the current animation, or the placement frame when nothing plays.
        /// It is the dat's own object.
        /// </summary>
        public AnimationFrame GetCurrAnimFrame()
        {
            if (CurrAnim == null)
                return PlacementFrame;

            return CurrAnim.Value.GetPartFrame(GetCurrFrameNumber());
        }

        public int GetCurrFrameNumber()
        {
            return (int)Math.Floor(FrameNumber);
        }

        public bool HasAnims()
        {
            return AnimList.Count != 0;
        }

        /// <summary>
        /// Adds an animation at the end. It becomes the one that repeats.
        /// </summary>
        public void AppendAnimation(in AnimData animData)
        {
            // an animation the dat does not have is not added
            if (!data.HasAnimation(animData.AnimId))
                return;

            NodePool<AnimSequenceNode>.AddLast(AnimList, new AnimSequenceNode(data.GetAnimation(animData.AnimId), animData));

            FirstCyclic = AnimList.Last;

            if (CurrAnim == null)
            {
                CurrAnim = AnimList.First;
                FrameNumber = CurrAnim.Value.GetStartingFrame();
            }
        }

        public void ClearAnimations()
        {
            while (AnimList.First != null)
                NodePool<AnimSequenceNode>.Remove(AnimList, AnimList.First);

            FirstCyclic = null;
            FrameNumber = 0;
            CurrAnim = null;
        }

        public void MultiplyCyclicAnimationFramerate(float rate)
        {
            var currNode = FirstCyclic;

            while (currNode != null)
            {
                currNode.ValueRef.MultiplyFramerate(rate);

                currNode = currNode.Next;
            }
        }

        public void RemoveAllLinkAnimations()
        {
            while (FirstCyclic != null && FirstCyclic.Previous != null)
            {
                if (CurrAnim == FirstCyclic.Previous)
                {
                    CurrAnim = FirstCyclic;

                    if (CurrAnim != null)
                        FrameNumber = CurrAnim.Value.GetStartingFrame();
                }

                NodePool<AnimSequenceNode>.Remove(AnimList, FirstCyclic.Previous);
            }
        }

        /// <summary>
        /// Removes the animation that repeats. The last link, if there is one, takes its place.
        /// </summary>
        public void RemoveCyclicAnims()
        {
            var node = FirstCyclic;

            while (node != null)
            {
                if (CurrAnim == node)
                {
                    CurrAnim = node.Previous;

                    if (CurrAnim != null)
                        FrameNumber = CurrAnim.Value.GetEndingFrame();
                    else
                        FrameNumber = 0.0f;
                }

                var next = node.Next;
                NodePool<AnimSequenceNode>.Remove(AnimList, node);
                node = next;
            }

            FirstCyclic = AnimList.Last;
        }

        /// <summary>
        /// Removes up to <paramref name="amount"/> links, the last one first.
        /// </summary>
        /// <exception cref="NullReferenceException">The sequence has no animation, and <paramref name="amount"/> is not 0.</exception>
        public void RemoveLinkAnimations(uint amount)
        {
            for (var i = 0; i < amount; i++)
            {
                if (FirstCyclic.Previous == null)
                    return;

                if (CurrAnim == FirstCyclic.Previous)
                {
                    CurrAnim = FirstCyclic;

                    if (CurrAnim != null)
                        FrameNumber = CurrAnim.Value.GetStartingFrame();
                }

                NodePool<AnimSequenceNode>.Remove(AnimList, FirstCyclic.Previous);
            }
        }

        /// <summary>
        /// Plays the animations for a time, and moves a frame by what they and the sequence's velocity and omega do to the object in that time.
        /// </summary>
        /// <param name="quantum">Seconds. A negative time plays backwards.</param>
        public void Update(float quantum, ref WorldFrame offsetFrame)
        {
            if (AnimList.First != null)
            {
                UpdateInternal(quantum, ref offsetFrame);
                Apricot();
            }
            else
                ApplyPhysics(ref offsetFrame, quantum, quantum);
        }

        private void UpdateInternal(float timeElapsed, ref WorldFrame frame)
        {
            // each pass plays one animation, to its end or until the time is used up
            while (true)
            {
                var currAnim = CurrAnim.Value;

                var framerate = currAnim.Framerate;
                var frametime = framerate * timeElapsed;

                var lastFrame = (int)Math.Floor(FrameNumber);

                FrameNumber += frametime;
                var frameTimeElapsed = 0.0f;
                var animDone = false;

                if (frametime > 0.0f)
                {
                    if (currAnim.HighFrame < Math.Floor(FrameNumber))
                    {
                        var frameOffset = FrameNumber - currAnim.HighFrame - 1.0f;

                        if (frameOffset < 0.0f)
                            frameOffset = 0.0f;

                        if (Math.Abs(framerate) > PhysicsGlobals.Epsilon)
                            frameTimeElapsed = frameOffset / framerate;

                        FrameNumber = currAnim.HighFrame;
                        animDone = true;
                    }

                    while (Math.Floor(FrameNumber) > lastFrame)
                    {
                        // An animation without position frames is combined with a frame that moves nothing. That is not left out:
                        // it turns a -0 in the frame into +0.
                        frame = WorldFrame.Combine(frame, currAnim.GetPosFrame(lastFrame));

                        if (Math.Abs(framerate) > PhysicsGlobals.Epsilon)
                            ApplyPhysics(ref frame, 1.0f / framerate, timeElapsed);

                        ExecuteHooks(currAnim.GetPartFrame(lastFrame), AnimationHookDir.Forward);
                        lastFrame++;
                    }
                }
                else if (frametime < 0.0f)
                {
                    if (currAnim.LowFrame > Math.Floor(FrameNumber))
                    {
                        var frameOffset = FrameNumber - currAnim.LowFrame;

                        if (frameOffset > 0.0f)
                            frameOffset = 0.0f;

                        if (Math.Abs(framerate) > PhysicsGlobals.Epsilon)
                            frameTimeElapsed = frameOffset / framerate;

                        FrameNumber = currAnim.LowFrame;
                        animDone = true;
                    }

                    while (Math.Floor(FrameNumber) < lastFrame)
                    {
                        frame.Subtract(currAnim.GetPosFrame(lastFrame));

                        if (Math.Abs(framerate) > PhysicsGlobals.Epsilon)
                            ApplyPhysics(ref frame, 1.0f / framerate, timeElapsed);

                        ExecuteHooks(currAnim.GetPartFrame(lastFrame), AnimationHookDir.Backward);
                        lastFrame--;
                    }
                }
                else
                {
                    if (Math.Abs(timeElapsed) > PhysicsGlobals.Epsilon)
                        ApplyPhysics(ref frame, timeElapsed, timeElapsed);
                }

                if (!animDone)
                    return;

                if (HookObj != null)
                {
                    if (AnimList.First != FirstCyclic)
                        HookObj.AddAnimHook(AnimationHook.AnimDoneHook);
                }

                AdvanceToNextAnimation(timeElapsed, ref frame);
                timeElapsed = frameTimeElapsed;
            }
        }

        private void AdvanceToNextAnimation(float timeElapsed, ref WorldFrame frame)
        {
            var currAnim = CurrAnim.Value;

            if (timeElapsed >= 0.0f)
            {
                if (currAnim.Framerate < 0.0f)
                {
                    if (currAnim.Anim.PosFrames.Count > 0)
                        frame.Subtract(currAnim.GetPosFrame((int)FrameNumber));

                    if (Math.Abs(currAnim.Framerate) > PhysicsGlobals.Epsilon)
                        ApplyPhysics(ref frame, 1.0f / currAnim.Framerate, timeElapsed);
                }

                if (CurrAnim.Next != null)
                    CurrAnim = CurrAnim.Next;
                else
                    CurrAnim = FirstCyclic;

                currAnim = CurrAnim.Value;

                FrameNumber = currAnim.GetStartingFrame();

                if (currAnim.Framerate > 0.0f)
                {
                    if (currAnim.Anim.PosFrames.Count > 0)
                        frame = WorldFrame.Combine(frame, currAnim.GetPosFrame((int)FrameNumber));

                    if (Math.Abs(currAnim.Framerate) > PhysicsGlobals.Epsilon)
                        ApplyPhysics(ref frame, 1.0f / currAnim.Framerate, timeElapsed);
                }
            }
            else
            {
                if (currAnim.Framerate >= 0.0f)
                {
                    if (currAnim.Anim.PosFrames.Count > 0)
                        frame.Subtract(currAnim.GetPosFrame((int)FrameNumber));

                    if (Math.Abs(currAnim.Framerate) > PhysicsGlobals.Epsilon)
                        ApplyPhysics(ref frame, 1.0f / currAnim.Framerate, timeElapsed);
                }

                if (CurrAnim.Previous != null)
                    CurrAnim = CurrAnim.Previous;
                else
                    CurrAnim = AnimList.Last;

                currAnim = CurrAnim.Value;

                FrameNumber = currAnim.GetEndingFrame();

                if (currAnim.Framerate < 0.0f)
                {
                    if (currAnim.Anim.PosFrames.Count > 0)
                        frame = WorldFrame.Combine(frame, currAnim.GetPosFrame((int)FrameNumber));

                    if (Math.Abs(currAnim.Framerate) > PhysicsGlobals.Epsilon)
                        ApplyPhysics(ref frame, 1.0f / currAnim.Framerate, timeElapsed);
                }
            }
        }

        /// <summary>
        /// Moves and turns a frame by the sequence's velocity and omega over a time. The time takes the sign of <paramref name="sign"/>.
        /// </summary>
        private void ApplyPhysics(ref WorldFrame frame, float quantum, float sign)
        {
            if (sign >= 0.0)
                quantum = Math.Abs(quantum);
            else
                quantum = -Math.Abs(quantum);

            frame.Origin += Velocity * quantum;
            frame.Rotate(Omega * quantum);
        }

        /// <summary>
        /// Drops the links that have been played: the animations before the current one.
        /// </summary>
        private void Apricot()
        {
            var node = AnimList.First;

            while (node != CurrAnim)
            {
                if (node == FirstCyclic)
                    break;

                NodePool<AnimSequenceNode>.Remove(AnimList, node);
                node = AnimList.First;
            }
        }

        private void ExecuteHooks(AnimationFrame animFrame, AnimationHookDir dir)
        {
            if (animFrame == null || HookObj == null)
                return;

            foreach (var hook in animFrame.Hooks)
            {
                if (hook.Direction == AnimationHookDir.Both || hook.Direction == dir)
                    HookObj.AddAnimHook(hook);
            }
        }
    }
}
