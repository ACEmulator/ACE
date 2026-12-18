using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.FileTypes
{
    [DatFileType(DatFileType.QualityFilter)]
    public class QualityFilter : FileType
    {
        public List<uint> IntStatFilter { get; set; } = new List<uint>();
        public List<uint> Int64StatFilter { get; set; } = new List<uint>();
        public List<uint> BoolStatFilter { get; set; } = new List<uint>();
        public List<uint> FloatStatFilter { get; set; } = new List<uint>();
        public List<uint> DidStatFilter { get; set; } = new List<uint>();
        public List<uint> IidStatFilter { get; set; } = new List<uint>();
        public List<uint> StringStatFilter { get; set; } = new List<uint>();
        public List<uint> PositionStatFilter { get; set; } = new List<uint>();

        public List<uint> AttributeStatFilter { get; set; } = new List<uint>();
        public List<uint> Attribute2ndStatFilter { get; set; } = new List<uint>();
        public List<uint> SkillStatFilter { get; set; } = new List<uint>();

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();
            uint numInt = reader.ReadUInt32();
            uint numInt64 = reader.ReadUInt32();
            uint numBool = reader.ReadUInt32();
            uint numFloat = reader.ReadUInt32();
            uint numDid = reader.ReadUInt32();
            uint numIid = reader.ReadUInt32();
            uint numString = reader.ReadUInt32();
            uint numPosition = reader.ReadUInt32();

            for (var i = 0; i < numInt; i++)
                IntStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numInt64; i++)
                Int64StatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numBool; i++)
                BoolStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numFloat; i++)
                FloatStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numDid; i++)
                DidStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numIid; i++)
                IidStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numString; i++)
                StringStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numPosition; i++)
                PositionStatFilter.Add(reader.ReadUInt32());

            uint numAttribute = reader.ReadUInt32();
            uint numAttribute2nd = reader.ReadUInt32();
            uint numSkill = reader.ReadUInt32();

            for (var i = 0; i < numAttribute; i++)
                AttributeStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numAttribute2nd; i++)
                Attribute2ndStatFilter.Add(reader.ReadUInt32());
            for (var i = 0; i < numSkill; i++)
                SkillStatFilter.Add(reader.ReadUInt32());
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write((uint)IntStatFilter.Count);
            writer.Write((uint)Int64StatFilter.Count);
            writer.Write((uint)BoolStatFilter.Count);
            writer.Write((uint)FloatStatFilter.Count);
            writer.Write((uint)DidStatFilter.Count);
            writer.Write((uint)IidStatFilter.Count);
            writer.Write((uint)StringStatFilter.Count);
            writer.Write((uint)PositionStatFilter.Count);

            PackFilter(writer, IntStatFilter);
            PackFilter(writer, Int64StatFilter);
            PackFilter(writer, BoolStatFilter);
            PackFilter(writer, FloatStatFilter);
            PackFilter(writer, DidStatFilter);
            PackFilter(writer, IidStatFilter);
            PackFilter(writer, StringStatFilter);
            PackFilter(writer, PositionStatFilter);

            writer.Write((uint)AttributeStatFilter.Count);
            writer.Write((uint)Attribute2ndStatFilter.Count);
            writer.Write((uint)SkillStatFilter.Count);

            PackFilter(writer, AttributeStatFilter);
            PackFilter(writer, Attribute2ndStatFilter);
            PackFilter(writer, SkillStatFilter);
        }

        private static void PackFilter(BinaryWriter writer, List<uint> filter)
        {
            foreach (var stat in filter)
                writer.Write(stat);
        }
    }
}
