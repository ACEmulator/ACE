using ACE.DatLoader.Entity;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ACE.DatLoader.FileTypes
{
    [DatFileType(DatFileType.MasterProperty)]
    public class MasterProperty : FileType
    {
        public const uint FILE_ID = 0x39000001;

        // m_emapper is an EnumMapper stored inside this file: its own id, its base map, then its table.
        public uint m_emapperId { get; set; }
        public uint m_emapperBaseEnumMap { get; set; }
        public Dictionary<uint, string> m_emapper { get; set; } = new Dictionary<uint, string>();
        public byte m_emapperBucketSizeIndex { get; set; }
        public Dictionary<uint, BasePropertyDesc> m_properties { get; set; } = new Dictionary<uint, BasePropertyDesc>();
        public byte m_propertiesBucketSizeIndex { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            m_emapperId = reader.ReadUInt32(); // 0
            m_emapperBaseEnumMap = reader.ReadUInt32(); // 0

            m_emapperBucketSizeIndex = reader.ReadByte(); // 5

            uint numEnums = reader.ReadCompressedUInt32();
            for(var i = 0; i < numEnums; i++)
            {
                var key = reader.ReadUInt32();
                var value = reader.ReadPString(1);
                m_emapper.Add(key, value);
            }

            m_propertiesBucketSizeIndex = reader.ReadByte(); // 6

            m_properties.UnpackSmartArray(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write(m_emapperId);
            writer.Write(m_emapperBaseEnumMap);

            writer.Write(m_emapperBucketSizeIndex);
            writer.WriteCompressedUInt32((uint)m_emapper.Count);
            foreach (var kvp in m_emapper)
            {
                writer.Write(kvp.Key);
                writer.WritePString(kvp.Value, 1);
            }

            writer.Write(m_propertiesBucketSizeIndex);
            m_properties.PackSmartArray(writer);
        }
    }
}
