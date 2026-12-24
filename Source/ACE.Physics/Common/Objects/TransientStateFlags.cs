using System;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The state of an object that follows from where it is and what it touches, and is worked out again as it moves.
    /// </summary>
    [Flags]
    public enum TransientStateFlags
    {
        Contact = 0x1,
        OnWalkable = 0x2,
        Sliding = 0x4,
        WaterContact = 0x8,
        StationaryFall = 0x10,
        StationaryStop = 0x20,
        StationaryStuck = 0x40,
        StationaryComplete = StationaryStuck | StationaryStop | StationaryFall,
        Active = 0x80,
        CheckEthereal = 0x100
    }
}
