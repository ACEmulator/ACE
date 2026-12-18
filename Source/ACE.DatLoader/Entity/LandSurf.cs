using System;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class LandSurf : IUnpackable, IPackable
    {
        public uint Type { get; set; }
        //public PalShift PalShift { get; set; } = new PalShift(); // This is used if Type == 1 (which we haven't seen yet)
        public TexMerge TexMerge { get; set; } = new TexMerge();

        public void Unpack(BinaryReader reader)
        {
            Type = reader.ReadUInt32(); // This is always 0

            if (Type == 1)
                throw new NotImplementedException();
            TexMerge.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Type);

            if (Type == 1)
                throw new NotImplementedException();
            TexMerge.Pack(writer);
        }
    }
}
