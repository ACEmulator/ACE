using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.Entity;
using ACE.Entity.Enum;
using static System.Net.Mime.MediaTypeNames;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// This is the client_portal.dat file 0x26000000; It's related to keyboard configuration.
    /// </summary>
    [DatFileType(DatFileType.ActionMap)]
    public class ActionMap : FileType
    {
        public Dictionary<uint, Dictionary<uint, ActionMapValue>> InputMaps { get; set; } = new Dictionary<uint, Dictionary<uint, ActionMapValue>>();
        public uint InputMapsBucketSize { get; set; }
        /// <summary>
        /// The bucket size of each input map's own table. The key is the InputMaps key.
        /// </summary>
        public Dictionary<uint, uint> InputMapBucketSizes { get; set; } = new Dictionary<uint, uint>();
        public uint StringTable { get; set; } // DID Value to lookup all the hashes in -- will be 0x23000005
        public Dictionary<uint, InputMapConflictsValue> ConflictingMaps { get; set; } = new Dictionary<uint, InputMapConflictsValue>();
        public byte ConflictingMapsBucketSizeIndex { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            InputMapsBucketSize = reader.ReadCompressedUInt32();
            uint count = reader.ReadCompressedUInt32();
            for (var i = 0; i < count; i++)
            {
                var key = reader.ReadUInt32();
                InputMapBucketSizes.Add(key, reader.ReadCompressedUInt32());
                uint valuesCount = reader.ReadCompressedUInt32();
                Dictionary<uint, ActionMapValue> values = new Dictionary<uint, ActionMapValue>();
                for (var j = 0; j < valuesCount; j++)
                {
                    uint valuesKey = reader.ReadUInt32();
                    ActionMapValue value = new ActionMapValue();
                    value.Unpack(reader);
                    values.Add(valuesKey, value);
                }
                InputMaps.Add(key, values);
            }

            StringTable = reader.ReadUInt32(); // Will be 0x23000005

            ConflictingMapsBucketSizeIndex = reader.ReadByte();
            uint conflictCount = reader.ReadCompressedUInt32();
            for (var i = 0; i < conflictCount; i++) {
                var key = reader.ReadUInt32();
                InputMapConflictsValue conflictValue = new InputMapConflictsValue();
                conflictValue.Unpack(reader);
                ConflictingMaps.Add(key, conflictValue);
            }
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.WriteCompressedUInt32(InputMapsBucketSize);
            writer.WriteCompressedUInt32((uint)InputMaps.Count);
            foreach (var inputMap in InputMaps)
            {
                writer.Write(inputMap.Key);

                writer.WriteCompressedUInt32(InputMapBucketSizes[inputMap.Key]);
                writer.WriteCompressedUInt32((uint)inputMap.Value.Count);
                foreach (var value in inputMap.Value)
                {
                    writer.Write(value.Key);
                    value.Value.Pack(writer);
                }
            }

            writer.Write(StringTable);

            writer.Write(ConflictingMapsBucketSizeIndex);
            ConflictingMaps.PackSmartArray(writer);
        }

    
    }
}
