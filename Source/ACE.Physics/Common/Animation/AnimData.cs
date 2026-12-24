namespace ACE.Physics.Common
{
    /// <summary>
    /// One animation to play: which one, between which frames and how fast.
    /// </summary>
    public readonly struct AnimData
    {
        public readonly uint AnimId;

        public readonly int LowFrame;

        /// <summary>
        /// Negative for the animation's last frame.
        /// </summary>
        public readonly int HighFrame;

        /// <summary>
        /// Frames a second. A negative rate plays the animation backwards.
        /// </summary>
        public readonly float Framerate;

        public AnimData(uint animId, int lowFrame, int highFrame, float framerate)
        {
            AnimId = animId;
            LowFrame = lowFrame;
            HighFrame = highFrame;
            Framerate = framerate;
        }

        /// <summary>
        /// An animation as a motion table has it, played <paramref name="speed"/> times as fast.
        /// </summary>
        public AnimData(DatLoader.Entity.AnimData animData, float speed)
        {
            AnimId = animData.AnimId;
            LowFrame = animData.LowFrame;
            HighFrame = animData.HighFrame;
            Framerate = animData.Framerate * speed;
        }
    }
}
