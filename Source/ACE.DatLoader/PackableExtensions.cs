using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader
{
    /// <summary>
    /// Each method writes what the method of the same name in UnpackableExtensions reads.
    /// PackItems writes the items without a count, for the callers that write the count themselves.
    /// Dictionaries are written in the order they enumerate.
    /// </summary>
    static class PackableExtensions
    {
        /// <summary>
        /// A SmartArray uses a Compressed UInt32 for the length.
        /// </summary>
        public static void PackSmartArray(this List<int> value, BinaryWriter writer)
        {
            writer.WriteCompressedUInt32((uint)value.Count);

            foreach (var item in value)
                writer.Write(item);
        }

        /// <summary>
        /// A SmartArray uses a Compressed UInt32 for the length.
        /// </summary>
        public static void PackSmartArray(this List<uint> value, BinaryWriter writer)
        {
            writer.WriteCompressedUInt32((uint)value.Count);

            foreach (var item in value)
                writer.Write(item);
        }

        /// <summary>
        /// A SmartArray uses a Compressed UInt32 for the length.
        /// </summary>
        public static void PackSmartArray<T>(this List<T> value, BinaryWriter writer) where T : IPackable
        {
            writer.WriteCompressedUInt32((uint)value.Count);

            foreach (var item in value)
                item.Pack(writer);
        }

        /// <summary>
        /// A SmartArray uses a Compressed UInt32 for the length.
        /// </summary>
        public static void PackSmartArray<T>(this Dictionary<ushort, T> value, BinaryWriter writer) where T : IPackable
        {
            writer.WriteCompressedUInt32((uint)value.Count);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        /// <summary>
        /// A SmartArray uses a Compressed UInt32 for the length.
        /// </summary>
        public static void PackSmartArray<T>(this Dictionary<int, T> value, BinaryWriter writer) where T : IPackable
        {
            writer.WriteCompressedUInt32((uint)value.Count);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        /// <summary>
        /// A SmartArray uses a Compressed UInt32 for the length.
        /// </summary>
        public static void PackSmartArray<T>(this Dictionary<uint, T> value, BinaryWriter writer) where T : IPackable
        {
            writer.WriteCompressedUInt32((uint)value.Count);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        /// <summary>
        /// A PackedHashTable uses a UInt16 for length, and a UInt16 for bucket size.
        /// </summary>
        public static void PackPackedHashTable(this Dictionary<uint, uint> value, BinaryWriter writer, ushort bucketSize)
        {
            writer.Write((ushort)value.Count);
            writer.Write(bucketSize);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                writer.Write(kvp.Value);
            }
        }

        /// <summary>
        /// A PackedHashTable uses a UInt16 for length, and a UInt16 for bucket size.
        /// </summary>
        public static void PackPackedHashTable<T>(this IDictionary<uint, T> value, BinaryWriter writer, ushort bucketSize) where T : IPackable
        {
            writer.Write((ushort)value.Count);
            writer.Write(bucketSize);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        /// <summary>
        /// A list that uses a Int32 for the length.
        /// </summary>
        public static void Pack(this List<uint> value, BinaryWriter writer)
        {
            writer.Write(value.Count);

            foreach (var item in value)
                writer.Write(item);
        }

        /// <summary>
        /// A list that uses a UInt32 for the length.
        /// </summary>
        public static void Pack<T>(this List<T> value, BinaryWriter writer) where T : IPackable
        {
            writer.Write((uint)value.Count);

            foreach (var item in value)
                item.Pack(writer);
        }

        public static void PackItems<T>(this List<T> value, BinaryWriter writer) where T : IPackable
        {
            foreach (var item in value)
                item.Pack(writer);
        }

        public static void PackItems<T>(this Dictionary<ushort, T> value, BinaryWriter writer) where T : IPackable
        {
            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        /// <summary>
        /// A Dictionary that uses a Int32 for the length.
        /// </summary>
        public static void Pack<T>(this Dictionary<int, T> value, BinaryWriter writer) where T : IPackable
        {
            writer.Write(value.Count);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        /// <summary>
        /// A Dictionary that uses a UInt32 for the length.
        /// </summary>
        public static void Pack<T>(this Dictionary<uint, T> value, BinaryWriter writer) where T : IPackable
        {
            writer.Write((uint)value.Count);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        public static void PackItems<T>(this Dictionary<uint, T> value, BinaryWriter writer) where T : IPackable
        {
            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }

        /// <summary>
        /// A Dictionary that uses a UInt32 for the length.
        /// </summary>
        public static void Pack<T>(this Dictionary<uint, Dictionary<uint, T>> value, BinaryWriter writer) where T : IPackable
        {
            writer.Write((uint)value.Count);

            foreach (var kvp in value)
            {
                writer.Write(kvp.Key);
                kvp.Value.Pack(writer);
            }
        }
    }
}
