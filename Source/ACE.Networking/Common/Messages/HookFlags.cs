using System;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// What the thing on a house's hook is, as its appraisal says.
    /// </summary>
    [Flags]
    public enum HookFlags : uint
    {
        None        = 0x0,
        Inscribable = 0x1,
        IsHealer    = 0x2,
        IsFood      = 0x4,
        IsLockpick  = 0x8,
    }
}
