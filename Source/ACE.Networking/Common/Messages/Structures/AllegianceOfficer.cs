using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// An officer of an allegiance, with the level of the office.
    /// </summary>
    public readonly record struct AllegianceOfficer(uint CharacterId, AllegianceOfficerLevel Level) : ITableEntry<AllegianceOfficer>
    {
        public static int MinSize => 8;

        public uint Key => (uint)CharacterId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            writer.WriteUInt32((uint)Level);
        }

        public static AllegianceOfficer Read(ref MessageReader reader)
        {
            var characterId = reader.ReadUInt32();
            var level = (AllegianceOfficerLevel)reader.ReadUInt32();

            return new AllegianceOfficer(characterId, level);
        }
    }
}
