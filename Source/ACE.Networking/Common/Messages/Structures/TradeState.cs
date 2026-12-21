using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A trade between two characters as one side sees it.<para />
    /// retail: Trade::Pack, Trade::UnPack
    /// </summary>
    /// <param name="Stamp">When the trade began.</param>
    /// <param name="Accepted">Whether this side has accepted.</param>
    /// <param name="Items">What this side offers.</param>
    /// <param name="PartnerItems">What the other side offers.</param>
    public readonly record struct TradeState(
        uint PartnerId,
        double Stamp,
        uint Status,
        uint InitiatorId,
        bool Accepted,
        bool PartnerAccepted,
        IReadOnlyList<ContentProfile> Items,
        IReadOnlyList<ContentProfile> PartnerItems) : IMessageStructure<TradeState>
    {
        public static int MinSize => 36;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PartnerId);
            writer.WriteDouble(Stamp);
            writer.WriteUInt32(Status);
            writer.WriteUInt32(InitiatorId);
            writer.WriteUInt32((uint)(Accepted ? 1 : 0));
            writer.WriteUInt32((uint)(PartnerAccepted ? 1 : 0));
            writer.WriteList(Items);
            writer.WriteList(PartnerItems);
        }

        public static TradeState Read(ref MessageReader reader)
        {
            var partnerId = reader.ReadUInt32();
            var stamp = reader.ReadDouble();
            var status = reader.ReadUInt32();
            var initiatorId = reader.ReadUInt32();
            var accepted = reader.ReadUInt32() != 0;
            var partnerAccepted = reader.ReadUInt32() != 0;
            var items = reader.ReadList<ContentProfile>();
            var partnerItems = reader.ReadList<ContentProfile>();

            return new TradeState(partnerId, stamp, status, initiatorId, accepted, partnerAccepted, items, partnerItems);
        }
    }
}
