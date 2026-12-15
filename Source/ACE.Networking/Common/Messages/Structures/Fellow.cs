namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A member of a fellowship.<para />
    /// retail: Fellow::Pack, Fellow::UnPack
    /// </summary>
    /// <param name="ShareLoot">Not zero when the member shares what it loots.</param>
    public readonly record struct Fellow(
        uint CharacterId,
        uint CpCached,
        uint LumCached,
        uint Level,
        uint MaxHealth,
        uint MaxStamina,
        uint MaxMana,
        uint Health,
        uint Stamina,
        uint Mana,
        uint ShareLoot,
        string Name) : ITableEntry<Fellow>
    {
        public static int MinSize => 46;

        public uint Key => (uint)CharacterId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            writer.WriteUInt32(CpCached);
            writer.WriteUInt32(LumCached);
            writer.WriteUInt32(Level);
            writer.WriteUInt32(MaxHealth);
            writer.WriteUInt32(MaxStamina);
            writer.WriteUInt32(MaxMana);
            writer.WriteUInt32(Health);
            writer.WriteUInt32(Stamina);
            writer.WriteUInt32(Mana);
            writer.WriteUInt32(ShareLoot);
            writer.WriteString16(Name);
        }

        public static Fellow Read(ref MessageReader reader)
        {
            var characterId = reader.ReadUInt32();
            var cpCached = reader.ReadUInt32();
            var lumCached = reader.ReadUInt32();
            var level = reader.ReadUInt32();
            var maxHealth = reader.ReadUInt32();
            var maxStamina = reader.ReadUInt32();
            var maxMana = reader.ReadUInt32();
            var health = reader.ReadUInt32();
            var stamina = reader.ReadUInt32();
            var mana = reader.ReadUInt32();
            var shareLoot = reader.ReadUInt32();
            var name = reader.ReadString16();

            return new Fellow(characterId, cpCached, lumCached, level, maxHealth, maxStamina, maxMana, health, stamina, mana, shareLoot, name);
        }
    }
}
