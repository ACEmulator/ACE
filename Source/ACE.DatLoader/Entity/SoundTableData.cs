using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ACE.DatLoader.Entity
{
    public class SoundTableData : IUnpackable, IPackable
    {
        public uint SoundId { get; set; } // Corresponds to the DatFileType.Wave
        public float Priority { get; set; }
        public float Probability { get; set; }
        public float Volume { get; set; }

        public void Unpack(BinaryReader reader)
        {
            SoundId = reader.ReadUInt32();
            Priority = reader.ReadSingle();
            Probability = reader.ReadSingle();
            Volume = reader.ReadSingle();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(SoundId);
            writer.Write(Priority);
            writer.Write(Probability);
            writer.Write(Volume);
        }
    }
}
