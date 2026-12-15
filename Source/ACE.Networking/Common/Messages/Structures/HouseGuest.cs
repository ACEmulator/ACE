namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A character that may enter a house.
    /// </summary>
    /// <param name="HasStorageAccess">Whether the guest may also use the house's storage.</param>
    public readonly record struct HouseGuest(uint CharacterId, bool HasStorageAccess) : IMessageStructure<HouseGuest>
    {
        public static int MinSize => 8;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            writer.WriteUInt32((uint)(HasStorageAccess ? 1 : 0));
        }

        public static HouseGuest Read(ref MessageReader reader)
        {
            var characterId = reader.ReadUInt32();
            var hasStorageAccess = reader.ReadUInt32() != 0;

            return new HouseGuest(characterId, hasStorageAccess);
        }
    }
}
