namespace ACE.Physics.Common
{
    public enum SetPositionError
    {
        OK = 0x0,
        GeneralFailure = 0x1,
        NoValidPosition = 0x2,
        NoCell = 0x3,
        Collided = 0x4,
        InvalidArguments = 0x100
    }
}
