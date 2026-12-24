using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One member of an allegiance, as the allegiance panel shows it.<para />
    /// retail: AllegianceData::Pack, AllegianceData::UnPack
    /// </summary>
    /// <param name="CpCached">The experience that the member has passed up and its patron has not yet taken.</param>
    /// <param name="CpTithed">The experience that the member has passed up in all.</param>
    /// <param name="Flags">The two flags that say which values are sent are set when it is written, from <paramref name="Level"/> and <paramref name="AllegianceAge"/>.</param>
    /// <param name="Rank">1 is the lowest.</param>
    /// <param name="Level">Null to not send it, which nothing has done since the last years of retail.</param>
    /// <param name="TimeOnline">The time that the member has played since it swore, in seconds. Sent in 32 bits with <paramref name="AllegianceAge"/>, and in 64 without.</param>
    /// <param name="AllegianceAge">The time since the member swore, in seconds. Null to not send it, which is the old layout.</param>
    public readonly record struct AllegianceData(
        uint CharacterId,
        uint CpCached,
        uint CpTithed,
        AllegianceIndex Flags,
        Gender Gender,
        HeritageGroup Heritage,
        ushort Rank,
        uint? Level,
        ushort Loyalty,
        ushort Leadership,
        ulong TimeOnline,
        uint? AllegianceAge,
        string Name) : IMessageStructure<AllegianceData>
    {
        private const AllegianceIndex Layout = AllegianceIndex.HasAllegianceAge | AllegianceIndex.HasPackedLevel;

        public static int MinSize => 36;

        public void Write(ref MessageWriter writer)
        {
            var flags = Flags & ~Layout;

            if (Level != null)
                flags |= AllegianceIndex.HasPackedLevel;

            if (AllegianceAge != null)
                flags |= AllegianceIndex.HasAllegianceAge;

            writer.WriteUInt32(CharacterId);
            writer.WriteUInt32(CpCached);
            writer.WriteUInt32(CpTithed);
            writer.WriteUInt32((uint)flags);
            writer.WriteByte((byte)Gender);
            writer.WriteByte((byte)Heritage);
            writer.WriteUInt16(Rank);

            if (Level != null)
                writer.WriteUInt32(Level.GetValueOrDefault());

            writer.WriteUInt16(Loyalty);
            writer.WriteUInt16(Leadership);

            if (AllegianceAge != null)
            {
                writer.WriteUInt32((uint)TimeOnline);
                writer.WriteUInt32(AllegianceAge.GetValueOrDefault());
            }
            else
                writer.WriteUInt64(TimeOnline);

            writer.WriteString16(Name);
        }

        public static AllegianceData Read(ref MessageReader reader)
        {
            var characterId = reader.ReadUInt32();
            var cpCached = reader.ReadUInt32();
            var cpTithed = reader.ReadUInt32();
            var flags = (AllegianceIndex)reader.ReadUInt32();
            var gender = (Gender)reader.ReadByte();
            var heritage = (HeritageGroup)reader.ReadByte();
            var rank = reader.ReadUInt16();

            uint? level = (flags & AllegianceIndex.HasPackedLevel) != 0 ? reader.ReadUInt32() : null;

            var loyalty = reader.ReadUInt16();
            var leadership = reader.ReadUInt16();

            ulong timeOnline;
            uint? allegianceAge = null;

            if ((flags & AllegianceIndex.HasAllegianceAge) != 0)
            {
                timeOnline = reader.ReadUInt32();
                allegianceAge = reader.ReadUInt32();
            }
            else
                timeOnline = reader.ReadUInt64();

            var name = reader.ReadString16();

            return new AllegianceData(characterId, cpCached, cpTithed, flags, gender, heritage, rank, level, loyalty, leadership, timeOnline, allegianceAge, name);
        }
    }
}
