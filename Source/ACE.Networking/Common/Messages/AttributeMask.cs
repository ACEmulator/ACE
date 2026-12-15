using System;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// The attributes and vitals of a creature that an appraisal can show as changed by an enchantment.
    /// </summary>
    [Flags]
    public enum AttributeMask : ushort
    {
        Strength     = 0x1,
        Endurance    = 0x2,
        Quickness    = 0x4,
        Coordination = 0x8,
        Focus        = 0x10,
        Self         = 0x20,
        Health       = 0x40,
        Stamina      = 0x80,
        Mana         = 0x100,
    }
}
