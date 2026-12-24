namespace ACE.Physics.Common
{
    /// <summary>
    /// The kinds of change to an object that the server numbers, each with its own counter.
    /// </summary>
    public enum PhysicsTimeStamp
    {
        Position = 0x0,
        Movement = 0x1,
        State = 0x2,
        Vector = 0x3,
        Teleport = 0x4,
        ServerControlledMove = 0x5,
        ForcePosition = 0x6,
        ObjDesc = 0x7,
        Instance = 0x8,
    }
}
