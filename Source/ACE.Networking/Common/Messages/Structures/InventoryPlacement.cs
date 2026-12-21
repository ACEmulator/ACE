using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Something that a character wears or wields.<para />
    /// retail: InventoryPlacement::Pack
    /// </summary>
    /// <param name="Location">Where it is worn or held.</param>
    /// <param name="Priority">The layer of clothing that it is drawn as.</param>
    public readonly record struct InventoryPlacement(uint ObjectId, EquipMask Location, CoverageMask Priority) : IMessageStructure<InventoryPlacement>
    {
        public static int MinSize => 12;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Location);
            writer.WriteUInt32((uint)Priority);
        }

        public static InventoryPlacement Read(ref MessageReader reader)
        {
            var objectId = reader.ReadUInt32();
            var location = (EquipMask)reader.ReadUInt32();
            var priority = (CoverageMask)reader.ReadUInt32();

            return new InventoryPlacement(objectId, location, priority);
        }
    }
}
