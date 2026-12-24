using System;

namespace ACE.Physics.Common
{
    [Flags]
    public enum SetPositionFlags
    {
        Placement = 0x1,
        Teleport = 0x2,
        Restore = 0x4,

        /// <summary>
        /// The object may be moved aside to find room.
        /// </summary>
        Slide = 0x10,

        DontCreateCells = 0x20,

        /// <summary>
        /// Try the place itself first, and places scattered around it when it has no room.
        /// </summary>
        Scatter = 0x100,

        /// <summary>
        /// Try places scattered around the place only.
        /// </summary>
        RandomScatter = 0x200,

        Line = 0x400,
        SendPositionEvent = 0x1000,
    }
}
