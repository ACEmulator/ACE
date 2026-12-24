using System;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// The values of a weapon that an appraisal can show as changed by an enchantment.
    /// </summary>
    [Flags]
    public enum WeaponMask : ushort
    {
        AttackSkill    = 0x1,
        MeleeDefense   = 0x2,
        Speed          = 0x4,
        Damage         = 0x8,
        DamageVariance = 0x10,
        DamageMod      = 0x20,
    }
}
