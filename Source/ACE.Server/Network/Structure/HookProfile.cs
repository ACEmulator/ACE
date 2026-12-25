using ACE.Entity.Enum;
using System;

namespace ACE.Server.Network.Structure
{
    [Flags]
    public enum HookFlags
    {
        None        = 0x0,
        Inscribable = 0x1,
        IsHealer    = 0x2,
        IsFood      = 0x4,
        IsLockpick  = 0x8
    };

    public class HookProfile
    {
        public HookFlags Flags = HookFlags.None;
        public EquipMask ValidLocations = EquipMask.None;
        public AmmoType AmmoType = AmmoType.None;
    }
}
