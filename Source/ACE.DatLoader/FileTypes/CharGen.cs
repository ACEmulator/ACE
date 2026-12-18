using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.Entity;

namespace ACE.DatLoader.FileTypes
{
    [DatFileType(DatFileType.CharacterGenerator)]
    public class CharGen : FileType
    {
        public const uint FILE_ID = 0x0E000002;

        public List<StarterArea> StarterAreas { get; set; } = new List<StarterArea>();
        public Dictionary<uint, HeritageGroupCG> HeritageGroups { get; set; } = new Dictionary<uint, HeritageGroupCG>();
        public byte HeritageGroupsBucketSizeIndex { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();
            reader.BaseStream.Position += 4; // The file's id again

            StarterAreas.UnpackSmartArray(reader);

            // HERITAGE GROUPS -- 11 standard player races and 2 Olthoi.
            HeritageGroupsBucketSizeIndex = reader.ReadByte();

            HeritageGroups.UnpackSmartArray(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);
            writer.Write(Id); // The file holds its id twice

            StarterAreas.PackSmartArray(writer);

            writer.Write(HeritageGroupsBucketSizeIndex);

            HeritageGroups.PackSmartArray(writer);
        }
    }
}
