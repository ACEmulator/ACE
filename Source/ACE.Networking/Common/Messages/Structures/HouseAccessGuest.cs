namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A guest of a house, as its owner sees the list of them.<para />
    /// retail: GuestInfo::Pack, GuestInfo::UnPack
    /// </summary>
    /// <param name="HasStorageAccess">Whether the guest may also use the storage of the house.</param>
    public readonly record struct HouseAccessGuest(uint CharacterId, bool HasStorageAccess, string Name) : ITableEntry<HouseAccessGuest>
    {
        public static int MinSize => 10;

        public uint Key => (uint)CharacterId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            writer.WriteUInt32((uint)(HasStorageAccess ? 1 : 0));
            writer.WriteString16(Name);
        }

        public static HouseAccessGuest Read(ref MessageReader reader)
        {
            var characterId = reader.ReadUInt32();
            var hasStorageAccess = reader.ReadUInt32() != 0;
            var name = reader.ReadString16();

            return new HouseAccessGuest(characterId, hasStorageAccess, name);
        }
    }
}
