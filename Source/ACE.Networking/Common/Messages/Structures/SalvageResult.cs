using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What the salvaging of things of one material gave.<para />
    /// retail: SalvageResult::Pack, SalvageResult::UnPack
    /// </summary>
    public readonly record struct SalvageResult(MaterialType Material, double Workmanship, uint Units) : IMessageStructure<SalvageResult>
    {
        public static int MinSize => 16;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Material);
            writer.WriteDouble(Workmanship);
            writer.WriteUInt32(Units);
        }

        public static SalvageResult Read(ref MessageReader reader)
        {
            var material = (MaterialType)reader.ReadUInt32();
            var workmanship = reader.ReadDouble();
            var units = reader.ReadUInt32();

            return new SalvageResult(material, workmanship, units);
        }
    }
}
