using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Who may enter a house.<para />
    /// retail: RestrictionDB::Pack, RestrictionDB::UnPack
    /// </summary>
    /// <param name="Flags">Bit 0 is set for a house that is open to everyone.</param>
    /// <param name="MonarchId">The monarch whose allegiance may enter, or zero.</param>
    /// <param name="Guests">In the order that they are sent in, which for retail is the order of the client's hash table.</param>
    public readonly record struct HouseRestrictions(uint Flags, uint MonarchId, IReadOnlyList<HouseGuest> Guests) : IMessageStructure<HouseRestrictions>
    {
        /// <summary>
        /// The one layout that retail servers sent at the end. The client also reads an older one, which this doesn't.
        /// </summary>
        public const uint Version = 0x10000002;

        /// <summary>
        /// The most guests, which are counted in 16 bits.
        /// </summary>
        public const int MaxGuests = 0xFFFF;

        // The size of the hash table as retail sent it. The client doesn't use it.
        private const ushort BucketCount = 768;

        public static int MinSize => 16;

        public bool IsOpen => (Flags & 1) != 0;

        /// <exception cref="System.ArgumentException">There are more than 65,535 guests.</exception>
        public void Write(ref MessageWriter writer)
        {
            var count = Guests?.Count ?? 0;

            if (count > MaxGuests)
                throw new System.ArgumentException($"A house can have at most {MaxGuests} guests.");

            writer.WriteUInt32(Version);
            writer.WriteUInt32(Flags);
            writer.WriteUInt32(MonarchId);
            writer.WriteUInt16((ushort)count);
            writer.WriteUInt16(BucketCount);

            for (var i = 0; i < count; i++)
                Guests[i].Write(ref writer);
        }

        public static HouseRestrictions Read(ref MessageReader reader)
        {
            if (reader.ReadUInt32() != Version)
                reader.Fail();

            var flags = reader.ReadUInt32();
            var monarchId = reader.ReadUInt32();
            var count = reader.ReadTableCount(HouseGuest.MinSize);

            if (count == 0)
                return new HouseRestrictions(flags, monarchId, System.Array.Empty<HouseGuest>());

            var guests = new HouseGuest[count];

            for (var i = 0; i < guests.Length; i++)
                guests[i] = HouseGuest.Read(ref reader);

            return new HouseRestrictions(flags, monarchId, guests);
        }
    }
}
