using System.Collections.Generic;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The house of the player's character: when it was bought, what is due and where it is.<para />
    /// retail: HouseData::Pack, HouseData::UnPack
    /// </summary>
    /// <param name="BuyTime">When it was bought, in seconds since 1970.</param>
    /// <param name="RentTime">When the period that rent is due for began, in seconds since 1970.</param>
    /// <param name="MaintenanceFree">Whether no rent is due for this period.</param>
    /// <param name="Buy">The price.</param>
    /// <param name="Rent">The rent for a period.</param>
    public readonly record struct HouseData(
        uint BuyTime,
        uint RentTime,
        HouseType Type,
        bool MaintenanceFree,
        IReadOnlyList<HousePayment> Buy,
        IReadOnlyList<HousePayment> Rent,
        WorldPosition Position) : IMessageStructure<HouseData>
    {
        public static int MinSize => 56;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BuyTime);
            writer.WriteUInt32(RentTime);
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32((uint)(MaintenanceFree ? 1 : 0));
            writer.WriteList(Buy);
            writer.WriteList(Rent);
            writer.WritePosition(Position);
        }

        public static HouseData Read(ref MessageReader reader)
        {
            var buyTime = reader.ReadUInt32();
            var rentTime = reader.ReadUInt32();
            var type = (HouseType)reader.ReadUInt32();
            var maintenanceFree = reader.ReadUInt32() != 0;
            var buy = reader.ReadList<HousePayment>();
            var rent = reader.ReadList<HousePayment>();
            var position = reader.ReadPosition();

            return new HouseData(buyTime, rentTime, type, maintenanceFree, buy, rent, position);
        }
    }
}
