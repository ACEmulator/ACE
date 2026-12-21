using System.IO;

namespace ACE.DatLoader.Entity
{
    public class GfxObjInfo : IUnpackable, IPackable
    {
        public uint Id { get; set; }
        public uint DegradeMode { get; set; }
        public float MinDist { get; set; }
        public float IdealDist { get; set; }
        public float MaxDist { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Id          = reader.ReadUInt32();
            DegradeMode = reader.ReadUInt32();
            MinDist     = reader.ReadSingle();
            IdealDist   = reader.ReadSingle();
            MaxDist     = reader.ReadSingle();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Id);
            writer.Write(DegradeMode);
            writer.Write(MinDist);
            writer.Write(IdealDist);
            writer.Write(MaxDist);
        }
    }
}
