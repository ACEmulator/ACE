namespace ACE.Physics.Common
{
    /// <summary>
    /// A motion in effect on an object, and the speed it was started with: a modifier or an action of a <see cref="MotionState"/>.
    /// </summary>
    public readonly struct MotionEntry
    {
        public readonly uint Id;

        public readonly float SpeedMod;

        public MotionEntry(uint id, float speedMod)
        {
            Id = id;
            SpeedMod = speedMod;
        }
    }
}
