namespace ACE.Physics.Common
{
    /// <summary>
    /// What one check of a moving object against something came to.
    /// </summary>
    public enum TransitionState
    {
        Invalid  = 0x0,
        OK       = 0x1,
        Collided = 0x2,
        Adjusted = 0x3,
        Slid     = 0x4
    }
}
