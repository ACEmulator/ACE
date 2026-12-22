using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.Entity;

namespace ACE.DatLoader.FileTypes
{
    [DatFileType(DatFileType.StringTable)]
    public class StringTable : FileType
    {
        public static uint CharacterTitle_FileID = 0x2300000E;

        public uint Language { get; set; } // This should always be 1 for English

        public byte Unknown { get; set; }

        public List<StringTableData> StringTableData { get; set; } = new List<StringTableData>();

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            Language = reader.ReadUInt32();

            Unknown = reader.ReadByte();

            StringTableData.UnpackSmartArray(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write(Language);

            writer.Write(Unknown);

            StringTableData.PackSmartArray(writer);
        }
    }
}
