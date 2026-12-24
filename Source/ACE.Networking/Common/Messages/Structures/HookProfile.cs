using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What the thing on a house's hook is.<para />
    /// retail: HookAppraisalProfile::Pack
    /// </summary>
    public readonly record struct HookProfile(HookFlags Flags, EquipMask ValidLocations, AmmoType AmmoType) : IMessageStructure<HookProfile>
    {
        public static int MinSize => 12;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Flags);
            writer.WriteUInt32((uint)ValidLocations);
            writer.WriteUInt32((uint)AmmoType);
        }

        public static HookProfile Read(ref MessageReader reader)
        {
            var flags = (HookFlags)reader.ReadUInt32();
            var validLocations = (EquipMask)reader.ReadUInt32();
            var ammoType = (AmmoType)reader.ReadUInt32();

            return new HookProfile(flags, validLocations, ammoType);
        }
    }
}
