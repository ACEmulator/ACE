using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ACE.DatLoader.Entity
{
    public class SoundData : IUnpackable, IPackable
    {

        public List<SoundTableData> Data { get; set; } = new List<SoundTableData>();
        public uint Unknown { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Data.Unpack(reader);
            Unknown = reader.ReadUInt32();
        }

        public void Pack(BinaryWriter writer)
        {
            Data.Pack(writer);
            writer.Write(Unknown);
        }
    }
}
