using System.IO;

namespace ACE.DatLoader.Entity
{
    public class EyeStripCG : IUnpackable, IPackable
    {
        public uint IconImage { get; set; }
        public uint IconImageBald { get; set; }
        public ObjDesc ObjDesc { get; set; } = new ObjDesc();
        public ObjDesc ObjDescBald { get; set; } = new ObjDesc();

        public void Unpack(BinaryReader reader)
        {
            IconImage = reader.ReadUInt32();
            IconImageBald = reader.ReadUInt32();

            ObjDesc.Unpack(reader);
            ObjDescBald.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(IconImage);
            writer.Write(IconImageBald);

            ObjDesc.Pack(writer);
            ObjDescBald.Pack(writer);
        }
    }
}
