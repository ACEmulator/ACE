using System;
using System.Buffers.Binary;
using System.Numerics;
using System.Text;

using ACE.Entity;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// Reads the fields of a message in order.<para />
    /// A read past the end returns zero and sets <see cref="Failed"/>, and so does every read after it.
    /// So the reader of a long message reads straight through and checks once at the end, and a short message is refused, not misread.<para />
    /// Padding is counted from the start of the span, so the span must begin at a multiple of 4 bytes into the message.
    /// </summary>
    public ref struct MessageReader
    {
        private readonly ReadOnlySpan<byte> message;
        private int position;

        public MessageReader(ReadOnlySpan<byte> message)
        {
            this.message = message;

            position = 0;
            Failed = false;
        }

        public readonly int Position => position;

        public readonly int Remaining => message.Length - position;

        public bool Failed { get; private set; }

        /// <summary>
        /// Refuses the message for a reason other than its length.
        /// </summary>
        public void Fail()
        {
            Failed = true;
        }

        public byte ReadByte()
        {
            var bytes = Take(1);

            return bytes.IsEmpty ? (byte)0 : bytes[0];
        }

        public ushort ReadUInt16()
        {
            var bytes = Take(2);

            return bytes.IsEmpty ? (ushort)0 : BinaryPrimitives.ReadUInt16LittleEndian(bytes);
        }

        public short ReadInt16()
        {
            return (short)ReadUInt16();
        }

        public uint ReadUInt32()
        {
            var bytes = Take(4);

            return bytes.IsEmpty ? 0 : BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        }

        public int ReadInt32()
        {
            return (int)ReadUInt32();
        }

        public ulong ReadUInt64()
        {
            var bytes = Take(8);

            return bytes.IsEmpty ? 0 : BinaryPrimitives.ReadUInt64LittleEndian(bytes);
        }

        public long ReadInt64()
        {
            return (long)ReadUInt64();
        }

        public float ReadSingle()
        {
            var bytes = Take(4);

            return bytes.IsEmpty ? 0 : BinaryPrimitives.ReadSingleLittleEndian(bytes);
        }

        public double ReadDouble()
        {
            var bytes = Take(8);

            return bytes.IsEmpty ? 0 : BinaryPrimitives.ReadDoubleLittleEndian(bytes);
        }

        public Vector3 ReadVector3()
        {
            var x = ReadSingle();
            var y = ReadSingle();
            var z = ReadSingle();

            return new Vector3(x, y, z);
        }

        /// <summary>
        /// Reads the four parts of an orientation, which are sent with W first.
        /// </summary>
        public Quaternion ReadQuaternion()
        {
            var w = ReadSingle();
            var x = ReadSingle();
            var y = ReadSingle();
            var z = ReadSingle();

            return new Quaternion(x, y, z, w);
        }

        /// <summary>
        /// Reads a cell, a place in it and an orientation.<para />
        /// retail: Position::UnPack, Frame::UnPack
        /// </summary>
        public WorldPosition ReadPosition()
        {
            var cell = ReadUInt32();
            var origin = ReadVector3();
            var orientation = ReadQuaternion();

            return new WorldPosition(cell, origin, orientation);
        }

        /// <summary>
        /// Reads bytes without copying them. The span is a part of the message.
        /// </summary>
        public ReadOnlySpan<byte> ReadSpan(int count)
        {
            return Take(count);
        }

        public byte[] ReadBytes(int count)
        {
            return Take(count).ToArray();
        }

        public void Skip(int count)
        {
            Take(count);
        }

        /// <summary>
        /// Skips the padding that brings the position to a multiple of 4 bytes. A message may end without it.<para />
        /// retail: PackObj::ALIGN_PTR
        /// </summary>
        public void Align()
        {
            position = Math.Min((position + 3) & ~3, message.Length);
        }

        /// <summary>
        /// Reads a 16-bit length, then the characters, then the padding. A length of 0xFFFF means that the real length follows in 32 bits.<para />
        /// retail: AC1Legacy::PStringBase::UnPack
        /// </summary>
        public string ReadString16()
        {
            var length = (int)ReadUInt16();

            if (length == 0xFFFF)
                length = ReadInt32();

            var characters = Take(length);

            Align();

            // retail: one terminator that was packed with the characters isn't part of the string
            if (!characters.IsEmpty && characters[characters.Length - 1] == 0)
                characters = characters.Slice(0, characters.Length - 1);

            return Failed ? null : WireText.GetString(characters);
        }

        /// <summary>
        /// Reads a count of characters in 1, 2 or 4 bytes, then that many 16-bit characters, with no padding.<para />
        /// retail: PStringBase&lt;unsigned short&gt;::Serialize
        /// </summary>
        public string ReadWideString()
        {
            var length = ReadCompressedCount(2);
            var characters = Take(length * 2);

            return Failed ? null : Encoding.Unicode.GetString(characters);
        }

        /// <summary>
        /// Reads the id of a dat file whose type is known, sent as its offset from the type's first id in 2 or 4 bytes.<para />
        /// An offset of zero is how no file is sent, and it is read as zero. The client reads it as the type's first id, which is no file either.<para />
        /// retail: Unpack_AsDataIDOfKnownType
        /// </summary>
        public uint ReadPackedDataId(uint firstId)
        {
            var offset = (uint)ReadUInt16();

            if ((offset & 0x8000) != 0)
                offset = ((offset & 0x3FFF) << 16) | ReadUInt16();

            return offset == 0 ? 0 : firstId + offset;
        }

        /// <summary>
        /// Reads a weenie class id sent in 2 or 4 bytes.<para />
        /// retail: Unpack_AsWClassIDCompressed
        /// </summary>
        public uint ReadPackedClassId()
        {
            var value = (uint)ReadUInt16();

            if ((value & 0x8000) == 0)
                return value;

            return ((value & 0x7FFF) << 16) | ReadUInt16();
        }

        /// <summary>
        /// Reads the 32-bit count of a list. A count that the rest of the message can't hold is refused before anything is allocated for it.<para />
        /// retail: PackableList::UnPack
        /// </summary>
        public int ReadCount(int smallestEntry)
        {
            return CheckCount(ReadUInt32(), smallestEntry);
        }

        /// <summary>
        /// Reads a list of structures: its 32-bit count, then that many.
        /// </summary>
        /// <returns>Never null.</returns>
        public T[] ReadList<T>() where T : IMessageStructure<T>
        {
            var count = ReadCount(T.MinSize);

            if (count == 0)
                return Array.Empty<T>();

            var list = new T[count];

            for (var i = 0; i < list.Length; i++)
                list[i] = T.Read(ref this);

            return list;
        }

        /// <summary>
        /// Reads a hash table: its count and its number of buckets, in 16 bits each, then its entries in the order that they were sent in.
        /// The number of buckets is the size of the sender's own table, which a reader here doesn't need.<para />
        /// retail: PackableHashTable::UnPack
        /// </summary>
        /// <returns>Never null.</returns>
        public T[] ReadTable<T>() where T : IMessageStructure<T>
        {
            var count = ReadTableCount(T.MinSize);

            if (count == 0)
                return Array.Empty<T>();

            var table = new T[count];

            for (var i = 0; i < table.Length; i++)
                table[i] = T.Read(ref this);

            return table;
        }

        /// <summary>
        /// Reads a list of texts: its 32-bit count, then that many.
        /// </summary>
        /// <returns>Never null.</returns>
        public string[] ReadString16List()
        {
            var count = ReadCount(2);

            if (count == 0)
                return Array.Empty<string>();

            var list = new string[count];

            for (var i = 0; i < list.Length; i++)
                list[i] = ReadString16();

            return list;
        }

        /// <summary>
        /// Reads a list of numbers: its 32-bit count, then that many.
        /// </summary>
        /// <returns>Never null.</returns>
        public uint[] ReadUInt32List()
        {
            var count = ReadCount(sizeof(uint));

            if (count == 0)
                return Array.Empty<uint>();

            var list = new uint[count];

            for (var i = 0; i < list.Length; i++)
                list[i] = ReadUInt32();

            return list;
        }

        /// <summary>
        /// Reads a list of numbers: its 32-bit count, then that many.
        /// </summary>
        /// <returns>Never null.</returns>
        public int[] ReadInt32List()
        {
            var count = ReadCount(sizeof(int));

            if (count == 0)
                return Array.Empty<int>();

            var list = new int[count];

            for (var i = 0; i < list.Length; i++)
                list[i] = ReadInt32();

            return list;
        }

        /// <summary>
        /// Reads the header of a hash table: the number of entries in the low 16 bits.
        /// The high 16 hold the sender's bucket count, which isn't needed.<para />
        /// retail: PackableHashTable::UnPack
        /// </summary>
        public int ReadTableCount(int smallestEntry)
        {
            return CheckCount(ReadUInt32() & 0xFFFF, smallestEntry);
        }

        /// <summary>
        /// Reads a number sent in 1, 2 or 4 bytes, as the client's own archives store their counts and lengths.<para />
        /// retail: SB_As32Bit_Compressed::Serialize
        /// </summary>
        public uint ReadCompressedUInt32()
        {
            var first = (uint)ReadByte();

            if ((first & 0x80) == 0)
                return first;

            var second = (uint)ReadByte();

            if ((first & 0x40) == 0)
                return ((first & 0x7F) << 8) | second;

            return ((((first & 0x3F) << 8) | second) << 16) | ReadUInt16();
        }

        /// <summary>
        /// Reads a count in that form, and refuses one that the rest of the message can't hold.
        /// </summary>
        public int ReadCompressedCount(int smallestEntry)
        {
            return CheckCount(ReadCompressedUInt32(), smallestEntry);
        }

        public bool TryReadUInt32(out uint value)
        {
            value = ReadUInt32();

            return !Failed;
        }

        public bool TryReadInt32(out int value)
        {
            value = ReadInt32();

            return !Failed;
        }

        public bool TryReadString16(out string value)
        {
            value = ReadString16();

            return !Failed;
        }

        private ReadOnlySpan<byte> Take(int count)
        {
            if (Failed || count < 0 || count > message.Length - position)
            {
                Failed = true;

                return default;
            }

            var taken = message.Slice(position, count);

            position += count;

            return taken;
        }

        /// <summary>
        /// Refuses a count that the rest of the message can't hold, before anything is allocated for it.
        /// </summary>
        /// <returns>The count, or zero when it is refused.</returns>
        public int CheckCount(uint count, int smallestEntry)
        {
            if (Failed || count > (uint)Remaining / (uint)smallestEntry)
            {
                Failed = true;

                return 0;
            }

            return (int)count;
        }
    }
}
