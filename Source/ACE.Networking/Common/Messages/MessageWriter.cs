using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

using ACE.Entity;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// Writes the fields of a message in order.<para />
    /// It starts in the caller's buffer, which can be on the stack. A message that outgrows it moves to an array from the pool,
    /// so <see cref="Dispose"/> has to follow, and then nothing is allocated for any message. A writer made with growable false throws instead.<para />
    /// Padding is counted from the start of the writer, so the writer must begin at a multiple of 4 bytes into the message.
    /// </summary>
    public ref struct MessageWriter
    {
        /// <summary>
        /// The longest text whose count still fits in the 2 bytes of <see cref="WriteWideString"/>
        /// </summary>
        public const int MaxWideStringLength = 0x3FFF;

        private readonly bool growable;

        private Span<byte> buffer;
        private byte[] rented;

        public MessageWriter(Span<byte> buffer, bool growable = false)
        {
            this.buffer = buffer;
            this.growable = growable;

            rented = null;
            Length = 0;
        }

        public int Length { get; private set; }

        /// <summary>
        /// What has been written. A write can move it, so it is to be read when the message is complete.
        /// </summary>
        public readonly ReadOnlySpan<byte> WrittenSpan => buffer.Slice(0, Length);

        /// <summary>
        /// Gives the array of a message that outgrew its buffer back to the pool.
        /// </summary>
        public void Dispose()
        {
            var array = rented;

            rented = null;
            buffer = default;
            Length = 0;

            if (array != null)
                ArrayPool<byte>.Shared.Return(array);
        }

        public void WriteByte(byte value)
        {
            Reserve(1)[0] = value;
        }

        public void WriteUInt16(ushort value)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(Reserve(2), value);
        }

        public void WriteInt16(short value)
        {
            WriteUInt16((ushort)value);
        }

        public void WriteUInt32(uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(Reserve(4), value);
        }

        public void WriteInt32(int value)
        {
            WriteUInt32((uint)value);
        }

        public void WriteUInt64(ulong value)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(Reserve(8), value);
        }

        public void WriteInt64(long value)
        {
            WriteUInt64((ulong)value);
        }

        public void WriteSingle(float value)
        {
            BinaryPrimitives.WriteSingleLittleEndian(Reserve(4), value);
        }

        public void WriteDouble(double value)
        {
            BinaryPrimitives.WriteDoubleLittleEndian(Reserve(8), value);
        }

        public void WriteVector3(Vector3 value)
        {
            var bytes = Reserve(12);

            BinaryPrimitives.WriteSingleLittleEndian(bytes, value.X);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.Slice(4), value.Y);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.Slice(8), value.Z);
        }

        /// <summary>
        /// Writes the four parts of an orientation, W first.
        /// </summary>
        public void WriteQuaternion(Quaternion value)
        {
            var bytes = Reserve(16);

            BinaryPrimitives.WriteSingleLittleEndian(bytes, value.W);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.Slice(4), value.X);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.Slice(8), value.Y);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.Slice(12), value.Z);
        }

        /// <summary>
        /// Writes a cell, a place in it and an orientation.<para />
        /// retail: Position::Pack, Frame::Pack
        /// </summary>
        public void WritePosition(in WorldPosition value)
        {
            WriteUInt32(value.Cell);
            WriteVector3(value.Frame.Origin);
            WriteQuaternion(value.Frame.Orientation);
        }

        /// <summary>
        /// Writes a list of structures: its 32-bit count, then each. A null list is written as an empty one.<para />
        /// retail: PackableList::Pack
        /// </summary>
        public void WriteList<T>(IReadOnlyList<T> list) where T : IMessageStructure<T>
        {
            var count = list?.Count ?? 0;

            WriteInt32(count);

            for (var i = 0; i < count; i++)
                list[i].Write(ref this);
        }

        /// <summary>
        /// Writes a hash table: its count and its number of buckets, in 16 bits each, then its entries in the order given.
        /// A null table is written as an empty one. <see cref="TableOrder"/> has the order that retail's servers sent.<para />
        /// retail: PackableHashTable::Pack
        /// </summary>
        /// <param name="buckets">
        /// The number that retail sent for this kind of table. The retail client makes its own table with as many, and sends that number back.
        /// It refuses a table that has entries and no buckets.
        /// </param>
        /// <exception cref="ArgumentException">There are more than 65,535 entries, or entries and no buckets.</exception>
        public void WriteTable<T>(IReadOnlyList<T> table, ushort buckets) where T : IMessageStructure<T>
        {
            var count = table?.Count ?? 0;

            if (count > ushort.MaxValue)
                throw new ArgumentException($"A table can have at most {ushort.MaxValue} entries.", nameof(table));

            if (count > 0 && buckets == 0)
                throw new ArgumentException("A table with entries needs buckets.", nameof(buckets));

            WriteUInt16((ushort)count);
            WriteUInt16(buckets);

            for (var i = 0; i < count; i++)
                table[i].Write(ref this);
        }

        /// <summary>
        /// Writes a list of texts: its 32-bit count, then each. A null list is written as an empty one.
        /// </summary>
        public void WriteString16List(IReadOnlyList<string> list)
        {
            var count = list?.Count ?? 0;

            WriteInt32(count);

            for (var i = 0; i < count; i++)
                WriteString16(list[i]);
        }

        /// <summary>
        /// Writes a list of numbers: its 32-bit count, then each. A null list is written as an empty one.
        /// </summary>
        public void WriteUInt32List(IReadOnlyList<uint> list)
        {
            var count = list?.Count ?? 0;

            WriteInt32(count);

            for (var i = 0; i < count; i++)
                WriteUInt32(list[i]);
        }

        /// <summary>
        /// Writes a list of numbers: its 32-bit count, then each. A null list is written as an empty one.
        /// </summary>
        public void WriteInt32List(IReadOnlyList<int> list)
        {
            var count = list?.Count ?? 0;

            WriteInt32(count);

            for (var i = 0; i < count; i++)
                WriteInt32(list[i]);
        }

        public void WriteBytes(scoped ReadOnlySpan<byte> bytes)
        {
            bytes.CopyTo(Reserve(bytes.Length));
        }

        /// <summary>
        /// Writes zeros up to a multiple of 4 bytes.<para />
        /// retail: PackObj::ALIGN_PTR
        /// </summary>
        public void Align()
        {
            var padding = -Length & 3;

            if (padding != 0)
                Reserve(padding).Clear();
        }

        /// <summary>
        /// Writes a 16-bit length, then the characters, then zeros up to a multiple of 4 bytes.
        /// A text of 65,535 bytes or more gets 0xFFFF there, and its length in 32 bits behind it. Null is written as the empty text.<para />
        /// retail: AC1Legacy::PStringBase::Pack
        /// </summary>
        public void WriteString16(string value)
        {
            value ??= string.Empty;

            var length = WireText.GetByteCount(value);

            if (length < 0xFFFF)
            {
                WriteUInt16((ushort)length);
            }
            else
            {
                WriteUInt16(0xFFFF);
                WriteInt32(length);
            }

            WireText.GetBytes(value, Reserve(length));

            Align();
        }

        /// <summary>
        /// How many bytes <see cref="WriteString16"/> takes for a text of this many bytes, when it starts at a multiple of 4 bytes.
        /// </summary>
        public static int GetString16Size(int length)
        {
            return ((length < 0xFFFF ? 2 : 6) + length + 3) & ~3;
        }

        /// <summary>
        /// How many bytes <see cref="WriteString16"/> takes for this text, when it starts at a multiple of 4 bytes.
        /// </summary>
        public static int GetString16Size(string value)
        {
            return GetString16Size(value == null ? 0 : WireText.GetByteCount(value));
        }

        /// <summary>
        /// Writes a count of characters in 1 or 2 bytes, then the characters in 16 bits each, with no padding.<para />
        /// retail: PStringBase&lt;unsigned short&gt;::Serialize, SB_As32Bit_Compressed::Serialize
        /// </summary>
        /// <exception cref="ArgumentException">The text is longer than 16,383 characters.</exception>
        public void WriteWideString(string value)
        {
            if (value.Length > MaxWideStringLength)
                throw new ArgumentException($"The text can be at most {MaxWideStringLength} characters.", nameof(value));

            WriteCompressedUInt32((uint)value.Length);

            Encoding.Unicode.GetBytes(value, Reserve(value.Length * 2));
        }

        public static int GetWideStringSize(string value)
        {
            return (value.Length < 0x80 ? 1 : 2) + (value.Length * 2);
        }

        /// <summary>
        /// Writes a number in 1, 2 or 4 bytes, as the client's own archives store their counts and lengths.<para />
        /// retail: SB_As32Bit_Compressed::Serialize
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The number needs more than 30 bits.</exception>
        public void WriteCompressedUInt32(uint value)
        {
            if (value < 0x80)
            {
                WriteByte((byte)value);
            }
            else if (value < 0x4000)
            {
                WriteByte((byte)(0x80 | (value >> 8)));
                WriteByte((byte)value);
            }
            else
            {
                ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 0x3FFFFFFFu);

                WriteByte((byte)(0xC0 | (value >> 24)));
                WriteByte((byte)(value >> 16));
                WriteUInt16((ushort)value);
            }
        }

        /// <summary>
        /// Writes a weenie class id in 2 bytes, or in 4 when it is over 32,767. The 4 bytes hold 31 bits.<para />
        /// retail: Pack_AsWClassIDCompressed
        /// </summary>
        public void WritePackedClassId(uint value)
        {
            if (value <= 0x7FFF)
            {
                WriteUInt16((ushort)value);

                return;
            }

            WriteUInt16((ushort)(0x8000 | (value >> 16)));
            WriteUInt16((ushort)value);
        }

        /// <summary>
        /// Writes the id of a dat file whose type is known, as its offset from the type's first id: in 2 bytes up to 16,383, and in 4 above.<para />
        /// Zero, for no file, is written as an offset of zero. An id below the type's first is no id of the type, and is written as the offset that it is.
        /// The 4 bytes hold 30 bits.<para />
        /// retail: Pack_AsDataIDOfKnownType
        /// </summary>
        public void WritePackedDataId(uint value, uint firstId)
        {
            var offset = value >= firstId ? value - firstId : value;

            if (offset <= 0x3FFF)
            {
                WriteUInt16((ushort)offset);

                return;
            }

            WriteUInt16((ushort)(0x8000 | ((offset >> 16) & 0x3FFF)));
            WriteUInt16((ushort)offset);
        }

        /// <summary>
        /// Writes a 32-bit number over one written earlier, as for a count that is known only after its entries.
        /// </summary>
        public readonly void WriteUInt32At(int position, uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(0, Length).Slice(position, 4), value);
        }

        /// <summary>
        /// Makes room for bytes at the end, and returns it for the caller to fill.
        /// </summary>
        private Span<byte> Reserve(int count)
        {
            if (count > buffer.Length - Length)
                Grow(count);

            var reserved = buffer.Slice(Length, count);

            Length += count;

            return reserved;
        }

        private void Grow(int count)
        {
            if (!growable)
                throw new InvalidOperationException("The message is longer than its buffer.");

            var array = ArrayPool<byte>.Shared.Rent(Math.Max(Length + count, buffer.Length * 2));

            buffer.Slice(0, Length).CopyTo(array);

            var old = rented;

            rented = array;
            buffer = array;

            if (old != null)
                ArrayPool<byte>.Shared.Return(old);
        }
    }
}
