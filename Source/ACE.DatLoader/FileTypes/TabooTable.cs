using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.Entity;

namespace ACE.DatLoader.FileTypes
{
    [DatFileType(DatFileType.TabooTable)]
    public class TabooTable : FileType
    {
        public const uint FILE_ID = 0x0E00001E;

        /// <summary>
        /// The key is a 32 bit flag variable, and only one flag is set per entry.<para />
        /// In the current dats, this isn't used for anything. All tables share the same values for any given flag.<para />
        /// It's possible the intended use for the flags was to separate words based on the type of offense, ie: racist, sexual, harassment, etc...
        /// </summary>
        public Dictionary<uint, TabooTableEntry> TabooTableEntries { get; set; } = new Dictionary<uint, TabooTableEntry>();
        public byte TabooTableEntriesBucketSizeIndex { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            // The client (TabooTable::Serialize) reads a table of tables: for each key, a table of pattern lists.
            // TabooTableEntry reads the inner table's header as Unknown1 and Unknown2: bucket size index 1, count 1, key 1.

            TabooTableEntriesBucketSizeIndex = reader.ReadByte();
            var length = reader.ReadCompressedUInt32();

            TabooTableEntries.Unpack(reader, length);
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write(TabooTableEntriesBucketSizeIndex);
            TabooTableEntries.PackSmartArray(writer);
        }

        /// <summary>
        /// This will search all the first entry to see if the input passes or fails.<para />
        /// Only the first entry is searched (for now) because they're all the same.
        /// </summary>
        public bool ContainsBadWord(string input)
        {
            foreach (var kvp in TabooTableEntries)
            {
                if (kvp.Value.ContainsBadWord(input))
                    return true;

                // If in the future, the dat is changed so that each entry has unique patterns, remove this break.
                break;
            }

            return false;
        }
    }
}
