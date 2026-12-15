using System;
using System.Collections.Generic;

using ACE.Entity;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// An allegiance as one of its members sees it: what is true of the whole, the monarch, and the members near to the one who looks.<para />
    /// retail: AllegianceHierarchy::Pack, AllegianceHierarchy::UnPack
    /// </summary>
    public readonly record struct AllegianceHierarchy : IMessageStructure<AllegianceHierarchy>
    {
        /// <summary>
        /// The one layout that retail servers sent at the end. The client also reads older ones, which this doesn't.
        /// </summary>
        public const ushort Version = 0x000B;

        /// <summary>
        /// The most members that the 16 bits of their count can say, the monarch among them.
        /// </summary>
        public const int MaxRecords = 0xFFFF;

        // The size of the officers' hash table as retail sent it. The client doesn't use it.
        private const ushort OfficerBuckets = 256;

        public static int MinSize => 80;

        public IReadOnlyList<AllegianceOfficer> Officers { get; init; }

        public IReadOnlyList<string> OfficerTitles { get; init; }

        public uint MonarchBroadcastTime { get; init; }

        public uint MonarchBroadcastsToday { get; init; }

        public uint SpokesBroadcastTime { get; init; }

        public uint SpokesBroadcastsToday { get; init; }

        /// <summary>
        /// The message of the day.
        /// </summary>
        public string Motd { get; init; }

        public string MotdSetBy { get; init; }

        /// <summary>
        /// The id of the allegiance's chat room.
        /// </summary>
        public uint ChatRoomId { get; init; }

        /// <summary>
        /// Where the allegiance's members can recall to.
        /// </summary>
        public WorldPosition BindPoint { get; init; }

        public string AllegianceName { get; init; }

        public uint NameLastSetTime { get; init; }

        public bool IsLocked { get; init; }

        public int ApprovedVassal { get; init; }

        /// <summary>
        /// Null for a character that is in no allegiance, and then no members are sent.
        /// </summary>
        public AllegianceData? Monarch { get; init; }

        /// <summary>
        /// The other members that are sent: the patron, the member itself and its vassals. Sent only with <see cref="Monarch"/>.
        /// </summary>
        public IReadOnlyList<AllegianceRecord> Records { get; init; }

        /// <exception cref="ArgumentException">There are more than 65,534 members besides the monarch.</exception>
        public void Write(ref MessageWriter writer)
        {
            var records = Monarch != null ? Records?.Count ?? 0 : 0;

            if (records > MaxRecords - 1)
                throw new ArgumentException($"An allegiance can be sent with at most {MaxRecords} members.");

            writer.WriteUInt16((ushort)(Monarch != null ? records + 1 : 0));
            writer.WriteUInt16(Version);
            writer.WriteTable(Officers, OfficerBuckets);
            writer.WriteString16List(OfficerTitles);
            writer.WriteUInt32(MonarchBroadcastTime);
            writer.WriteUInt32(MonarchBroadcastsToday);
            writer.WriteUInt32(SpokesBroadcastTime);
            writer.WriteUInt32(SpokesBroadcastsToday);
            writer.WriteString16(Motd);
            writer.WriteString16(MotdSetBy);
            writer.WriteUInt32(ChatRoomId);
            writer.WritePosition(BindPoint);
            writer.WriteString16(AllegianceName);
            writer.WriteUInt32(NameLastSetTime);
            writer.WriteUInt32((uint)(IsLocked ? 1 : 0));
            writer.WriteInt32(ApprovedVassal);

            if (Monarch == null)
                return;

            Monarch.GetValueOrDefault().Write(ref writer);

            for (var i = 0; i < records; i++)
                Records[i].Write(ref writer);
        }

        public static AllegianceHierarchy Read(ref MessageReader reader)
        {
            var recordCount = (uint)reader.ReadUInt16();

            if (reader.ReadUInt16() != Version)
                reader.Fail();

            var hierarchy = new AllegianceHierarchy
            {
                Officers = reader.ReadTable<AllegianceOfficer>(),
                OfficerTitles = reader.ReadString16List(),
                MonarchBroadcastTime = reader.ReadUInt32(),
                MonarchBroadcastsToday = reader.ReadUInt32(),
                SpokesBroadcastTime = reader.ReadUInt32(),
                SpokesBroadcastsToday = reader.ReadUInt32(),
                Motd = reader.ReadString16(),
                MotdSetBy = reader.ReadString16(),
                ChatRoomId = reader.ReadUInt32(),
                BindPoint = reader.ReadPosition(),
                AllegianceName = reader.ReadString16(),
                NameLastSetTime = reader.ReadUInt32(),
                IsLocked = reader.ReadUInt32() != 0,
                ApprovedVassal = reader.ReadInt32(),
                Records = Array.Empty<AllegianceRecord>(),
            };

            if (recordCount == 0)
                return hierarchy;

            var monarch = AllegianceData.Read(ref reader);
            var count = reader.CheckCount(recordCount - 1, AllegianceRecord.MinSize);

            if (count == 0)
                return hierarchy with { Monarch = monarch };

            var records = new AllegianceRecord[count];

            for (var i = 0; i < records.Length; i++)
                records[i] = AllegianceRecord.Read(ref reader);

            return hierarchy with { Monarch = monarch, Records = records };
        }
    }
}
