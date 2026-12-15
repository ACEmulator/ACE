namespace ACE.Physics.Common
{
    /// <summary>
    /// A motion that a <see cref="MotionTableManager"/> waits for: it is done when this many of the sequence's animations have ended.
    /// </summary>
    public sealed class AnimNode
    {
        public readonly uint Motion;

        /// <summary>
        /// Set to 0 when the animations are taken out of the sequence before they are played.
        /// </summary>
        public uint NumAnims;

        public AnimNode(uint motion, uint numAnims)
        {
            Motion = motion;
            NumAnims = numAnims;
        }
    }
}
