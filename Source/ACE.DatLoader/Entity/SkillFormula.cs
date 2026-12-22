using System.IO;
using ACE.Entity.Enum.Properties;

namespace ACE.DatLoader.Entity
{
    public class SkillFormula : IUnpackable, IPackable
    {
        public uint W { get; set; }
        public uint X { get; set; }
        public uint Y { get; set; }
        public uint Z { get; set; }
        public uint Attr1 { get; set; }
        public uint Attr2 { get; set; }

        public void Unpack(BinaryReader reader)
        {
            W = reader.ReadUInt32();
            X = reader.ReadUInt32();
            Y = reader.ReadUInt32();
            Z = reader.ReadUInt32();

            Attr1 = reader.ReadUInt32();
            Attr2 = reader.ReadUInt32();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(W);
            writer.Write(X);
            writer.Write(Y);
            writer.Write(Z);

            writer.Write(Attr1);
            writer.Write(Attr2);
        }

        public SkillFormula() { }

        public SkillFormula(PropertyAttribute attr1, PropertyAttribute attr2, uint divisor)
        {
            Attr1 = (uint)attr1;
            Attr2 = (uint)attr2;
            Z = divisor;
            X = 1;
        }
    }
}
