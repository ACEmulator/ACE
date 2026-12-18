using System.IO;

namespace ACE.DatLoader.Entity
{
    public class SkyObjectReplace : IUnpackable, IPackable
    {
        public uint ObjectIndex { get; set; }
        public uint GFXObjId { get; set; }
        public float Rotate { get; set; }
        public float Transparent { get; set; }
        public float Luminosity { get; set; }
        public float MaxBright { get; set; }

        public void Unpack(BinaryReader reader)
        {
            ObjectIndex = reader.ReadUInt32();
            GFXObjId    = reader.ReadUInt32();
            Rotate      = reader.ReadSingle();
            Transparent = reader.ReadSingle();
            Luminosity  = reader.ReadSingle();
            MaxBright   = reader.ReadSingle();

            reader.AlignBoundary();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(ObjectIndex);
            writer.Write(GFXObjId);
            writer.Write(Rotate);
            writer.Write(Transparent);
            writer.Write(Luminosity);
            writer.Write(MaxBright);

            writer.AlignBoundary();
        }
    }
}
