using System;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// The values of a piece of armor that an appraisal can show as changed by an enchantment.
    /// </summary>
    [Flags]
    public enum ArmorMask : ushort
    {
        ArmorLevel            = 0x1,
        SlashingProtection    = 0x2,
        PiercingProtection    = 0x4,
        BludgeoningProtection = 0x8,
        ColdProtection        = 0x10,
        FireProtection        = 0x20,
        AcidProtection        = 0x40,
        LightningProtection   = 0x80,
    }
}
