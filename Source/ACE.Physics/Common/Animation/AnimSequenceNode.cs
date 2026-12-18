using ACE.DatLoader.Entity;
using ACE.DatLoader.FileTypes;
using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// An animation in a <see cref="Sequence"/>: the frames of it to play, and how fast.
    /// </summary>
    public struct AnimSequenceNode
    {
        /// <summary>
        /// The dat's own object. An animation that the portal dat does not have has no frames, and 0 for its id.
        /// </summary>
        public readonly Animation Anim;

        /// <summary>
        /// Frames a second. A negative rate plays from the high frame down to the low one.
        /// </summary>
        public float Framerate;

        public int LowFrame;

        public int HighFrame;

        /// <summary>
        /// The frames asked for are brought within the animation. For an animation without frames both become -1.
        /// </summary>
        public AnimSequenceNode(Animation anim, in AnimData animData)
        {
            Anim = anim;
            Framerate = animData.Framerate;
            LowFrame = animData.LowFrame;
            HighFrame = animData.HighFrame;

            if (HighFrame < 0)
                HighFrame = (int)(Anim.NumFrames - 1);

            if (LowFrame >= Anim.NumFrames)
                LowFrame = (int)(Anim.NumFrames - 1);

            if (HighFrame >= Anim.NumFrames)
                HighFrame = (int)(Anim.NumFrames - 1);

            if (LowFrame > HighFrame)
                HighFrame = LowFrame;
        }

        /// <summary>
        /// The frame number at which the animation starts: just under the end of the high frame when it plays backwards.
        /// </summary>
        public readonly float GetStartingFrame()
        {
            if (Framerate >= 0.0f)
                return LowFrame;
            else
                return HighFrame + 1 - PhysicsGlobals.Epsilon;
        }

        public readonly float GetEndingFrame()
        {
            if (Framerate >= 0.0f)
                return HighFrame + 1 - PhysicsGlobals.Epsilon;
            else
                return LowFrame;
        }

        /// <summary>
        /// The parts in a frame, or null for a frame that the animation does not have.
        /// </summary>
        public readonly AnimationFrame GetPartFrame(int frameIdx)
        {
            if (frameIdx < 0 || frameIdx >= Anim.NumFrames)
                return null;

            return Anim.PartFrames[frameIdx];
        }

        /// <summary>
        /// How the object moves in a frame. A frame that the animation does not have moves nothing.
        /// </summary>
        public readonly WorldFrame GetPosFrame(int frameIdx)
        {
            if (frameIdx < 0 || frameIdx >= Anim.PosFrames.Count)
                return WorldFrame.Identity;

            return Anim.PosFrames[frameIdx].ToWorldFrame();
        }

        /// <summary>
        /// A negative multiplier turns the direction of play around, and swaps the low and the high frame with it.
        /// </summary>
        public void MultiplyFramerate(float multiplier)
        {
            if (multiplier < 0.0f)
            {
                var swap = LowFrame;
                LowFrame = HighFrame;
                HighFrame = swap;
            }

            Framerate *= multiplier;
        }
    }
}
