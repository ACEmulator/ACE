using ACE.DatLoader.Entity;
using System;
using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.FileTypes
{
    [DatFileType(DatFileType.NameFilterTable)]
    public class NameFilterTable : FileType
    {
        public const uint FILE_ID = 0x0E000020;

        // Key is the language id (1 is english, only one that exists)
        public Dictionary<uint, NameFilterLanguageData> LanguageData { get; set; } = new Dictionary<uint, NameFilterLanguageData>();
        public byte LanguageDataBucketSizeIndex { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            LanguageDataBucketSizeIndex = reader.ReadByte();
            uint totalObjects = reader.ReadCompressedUInt32();
            for (var i = 0; i < totalObjects; i++)
            {
                uint key = reader.ReadUInt32();
                NameFilterLanguageData val = new NameFilterLanguageData();
                val.Unpack(reader);
                LanguageData.Add(key, val);
            }
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write(LanguageDataBucketSizeIndex);
            LanguageData.PackSmartArray(writer);
        }
    }
}
