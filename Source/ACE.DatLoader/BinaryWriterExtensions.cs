using System;
using System.IO;
using System.Numerics;

namespace ACE.DatLoader
{
    /// <summary>
    /// Each method writes what the method of the same name in BinaryReaderExtensions reads.
    /// </summary>
    static class BinaryWriterExtensions
    {
        /// <summary>
        /// Pads the stream with zeros to the next DWORD boundary.
        /// </summary>
        public static void AlignBoundary(this BinaryWriter writer)
        {
            long alignDelta = writer.BaseStream.Position % 4;

            if (alignDelta != 0)
            {
                for (var i = alignDelta; i < 4; i++)
                    writer.Write((byte)0);
            }
        }

        /// <summary>
        /// A Compressed UInt32 is 1 byte under 0x80, 2 bytes under 0x4000 and 4 bytes above.
        /// </summary>
        public static void WriteCompressedUInt32(this BinaryWriter writer, uint value)
        {
            if (value < 0x80)
            {
                writer.Write((byte)value);
            }
            else if (value < 0x4000)
            {
                writer.Write((byte)(0x80 | (value >> 8)));
                writer.Write((byte)value);
            }
            else
            {
                if (value > 0x3FFFFFFF)
                    throw new ArgumentOutOfRangeException(nameof(value), "A Compressed UInt32 holds 30 bits.");

                writer.Write((byte)(0xC0 | (value >> 24)));
                writer.Write((byte)(value >> 16));
                writer.Write((ushort)value);
            }
        }

        /// <summary>
        /// Writes value without knownType: as one UInt16 under 0x4000, as two above. 0 is written as the first id of the type.
        /// The limit is the client's (Pack_AsDataIDOfKnownType). A reader takes one UInt16 for anything under 0x8000.
        /// </summary>
        public static void WriteAsDataIDOfKnownType(this BinaryWriter writer, uint value, uint knownType)
        {
            var id = value == 0 ? 0 : value - knownType;

            if (id < 0x4000)
            {
                writer.Write((ushort)id);
            }
            else
            {
                if (id > 0x3FFFFFFF)
                    throw new ArgumentOutOfRangeException(nameof(value), "The id does not belong to the known type.");

                writer.Write((ushort)(0x8000 | (id >> 16)));
                writer.Write((ushort)id);
            }
        }

        /// <summary>
        /// Writes a string behind its length, which takes sizeOfLength bytes.
        /// </summary>
        public static void WritePString(this BinaryWriter writer, string value, uint sizeOfLength = 2)
        {
            byte[] thestring = System.Text.Encoding.Default.GetBytes(value);

            switch (sizeOfLength)
            {
                case 1:
                    if (thestring.Length > byte.MaxValue)
                        throw new ArgumentException("The string is longer than 255 bytes.", nameof(value));
                    writer.Write((byte)thestring.Length);
                    break;
                case 2:
                default:
                    if (thestring.Length > ushort.MaxValue)
                        throw new ArgumentException("The string is longer than 65,535 bytes.", nameof(value));
                    writer.Write((ushort)thestring.Length);
                    break;
            }

            writer.Write(thestring);
        }

        /// <summary>
        /// Writes a string behind its 2-byte length, with the nibbles of each byte swapped.
        /// </summary>
        public static void WriteObfuscatedString(this BinaryWriter writer, string value)
        {
            byte[] thestring = System.Text.Encoding.GetEncoding(1252).GetBytes(value);

            if (thestring.Length > ushort.MaxValue)
                throw new ArgumentException("The string is longer than 65,535 bytes.", nameof(value));

            for (var i = 0; i < thestring.Length; i++)
                thestring[i] = (byte)((thestring[i] >> 4) | (thestring[i] << 4));

            writer.Write((ushort)thestring.Length);
            writer.Write(thestring);
        }

        public static void WriteUnicodeString(this BinaryWriter writer, string value)
        {
            writer.WriteCompressedUInt32((uint)value.Length);

            foreach (var c in value)
                writer.Write((ushort)c);
        }

        /// <summary>
        /// Writes a Vector3 as 3 floats, x y z
        /// </summary>
        public static void WriteVector3(this BinaryWriter writer, Vector3 value)
        {
            writer.Write(value.X);
            writer.Write(value.Y);
            writer.Write(value.Z);
        }
    }
}
