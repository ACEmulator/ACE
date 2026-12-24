namespace ACE.Physics.Common
{
    /// <summary>
    /// Which of the objects that can be seen from a cell are asked for.
    /// </summary>
    public enum VisibleObjectType
    {
        All,
        Players,

        /// <summary>
        /// The objects the asking object could attack: what they are depends on what it is.
        /// </summary>
        AttackTargets,
    }
}
