using System;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// What is known of a member of an allegiance, and which of its values are sent.
    /// </summary>
    [Flags]
    public enum AllegianceIndex : uint
    {
        Undefined           = 0x0,
        LoggedIn            = 0x1,
        Update              = 0x2,

        /// <summary>
        /// The time since the member swore is sent, and the time online in 32 bits. Set when the data is written, from its values.
        /// </summary>
        HasAllegianceAge    = 0x4,

        /// <summary>
        /// The level is sent. Set when the data is written, from its values.
        /// </summary>
        HasPackedLevel      = 0x8,
        MayPassupExperience = 0x10,
    }
}
