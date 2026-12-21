namespace ACE.Physics.Common
{
    public enum TargetStatus
    {
        Undefined  = 0x0,
        OK         = 0x1,
        ExitWorld  = 0x2,
        Teleported = 0x3,
        Contained  = 0x4,
        Parented   = 0x5,
        TimedOut   = 0x6,
    }
}
