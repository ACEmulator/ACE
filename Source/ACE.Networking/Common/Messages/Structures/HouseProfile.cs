using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A house as its sign tells of it: who owns it, who may buy it and what it costs.<para />
    /// retail: HouseProfile::Pack, HouseProfile::UnPack
    /// </summary>
    /// <param name="DwellingId">The number of the house.</param>
    /// <param name="OwnerId">The character that owns it, or zero.</param>
    /// <param name="MinLevel">The lowest level that may buy it, or -1.</param>
    /// <param name="MaxLevel">The highest level that may buy it, or -1.</param>
    /// <param name="MinAllegianceRank">The lowest rank that may buy it, or -1.</param>
    /// <param name="MaxAllegianceRank">The highest rank that may buy it, or -1.</param>
    /// <param name="MaintenanceFree">Whether no rent is due for this period.</param>
    /// <param name="Buy">The price.</param>
    /// <param name="Rent">The rent for a period.</param>
    public readonly record struct HouseProfile(
        uint DwellingId,
        uint OwnerId,
        HouseBitfield Flags,
        int MinLevel,
        int MaxLevel,
        int MinAllegianceRank,
        int MaxAllegianceRank,
        bool MaintenanceFree,
        HouseType Type,
        string OwnerName,
        IReadOnlyList<HousePayment> Buy,
        IReadOnlyList<HousePayment> Rent) : IMessageStructure<HouseProfile>
    {
        public static int MinSize => 46;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(DwellingId);
            writer.WriteUInt32(OwnerId);
            writer.WriteUInt32((uint)Flags);
            writer.WriteInt32(MinLevel);
            writer.WriteInt32(MaxLevel);
            writer.WriteInt32(MinAllegianceRank);
            writer.WriteInt32(MaxAllegianceRank);
            writer.WriteUInt32((uint)(MaintenanceFree ? 1 : 0));
            writer.WriteUInt32((uint)Type);
            writer.WriteString16(OwnerName);
            writer.WriteList(Buy);
            writer.WriteList(Rent);
        }

        public static HouseProfile Read(ref MessageReader reader)
        {
            var dwellingId = reader.ReadUInt32();
            var ownerId = reader.ReadUInt32();
            var flags = (HouseBitfield)reader.ReadUInt32();
            var minLevel = reader.ReadInt32();
            var maxLevel = reader.ReadInt32();
            var minAllegianceRank = reader.ReadInt32();
            var maxAllegianceRank = reader.ReadInt32();
            var maintenanceFree = reader.ReadUInt32() != 0;
            var type = (HouseType)reader.ReadUInt32();
            var ownerName = reader.ReadString16();
            var buy = reader.ReadList<HousePayment>();
            var rent = reader.ReadList<HousePayment>();

            return new HouseProfile(dwellingId, ownerId, flags, minLevel, maxLevel, minAllegianceRank, maxAllegianceRank, maintenanceFree, type, ownerName, buy, rent);
        }
    }
}
