using System.IO;

namespace ACE.DatLoader.Entity
{
    public class HairStyleCG : IUnpackable, IPackable
    {
        public uint IconImage { get; set; }
        public bool Bald { get; set; }
        public uint AlternateSetup { get; set; }
        public ObjDesc ObjDesc { get; set; } = new ObjDesc();

        public void Unpack(BinaryReader reader)
        {
            IconImage       = reader.ReadUInt32();
            Bald            = (reader.ReadByte() == 1);
            AlternateSetup  = reader.ReadUInt32();

            ObjDesc.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(IconImage);
            writer.Write((byte)(Bald ? 1 : 0));
            writer.Write(AlternateSetup);

            ObjDesc.Pack(writer);
        }
    }
}
