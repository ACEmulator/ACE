using System.IO;

namespace ACE.DatLoader.Entity
{
    public class FaceStripCG : IUnpackable, IPackable
    {
        public uint IconImage { get; set; }
        public ObjDesc ObjDesc { get; set; } = new ObjDesc();

        public void Unpack(BinaryReader reader)
        {
            IconImage = reader.ReadUInt32();

            ObjDesc.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(IconImage);

            ObjDesc.Pack(writer);
        }
    }
}
