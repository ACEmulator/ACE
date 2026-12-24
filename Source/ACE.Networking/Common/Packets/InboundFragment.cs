using System;
using System.Buffers.Binary;

namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// One fragment of a message, as it sits in a received packet.<para />
    /// retail: BlobFragHeader_t
    /// </summary>
    public readonly ref struct InboundFragment
    {
        /// <summary>
        /// The message's sequence number: the low half of its 64-bit blob id.
        /// </summary>
        public readonly uint Sequence;

        /// <summary>
        /// The high half of the blob id.
        /// </summary>
        public readonly uint Id;

        /// <summary>
        /// How many fragments the message has
        /// </summary>
        public readonly ushort Count;

        /// <summary>
        /// Which of the message's fragments this one is, from 0
        /// </summary>
        public readonly ushort Index;

        public readonly ushort Queue;

        public readonly ReadOnlySpan<byte> Data;

        /// <param name="fragment">One whole fragment: its header, then its data</param>
        public InboundFragment(ReadOnlySpan<byte> fragment)
        {
            Sequence = BinaryPrimitives.ReadUInt32LittleEndian(fragment);
            Id = BinaryPrimitives.ReadUInt32LittleEndian(fragment.Slice(4));
            Count = BinaryPrimitives.ReadUInt16LittleEndian(fragment.Slice(8));
            // The size at 10 is the length of the fragment itself
            Index = BinaryPrimitives.ReadUInt16LittleEndian(fragment.Slice(12));
            Queue = BinaryPrimitives.ReadUInt16LittleEndian(fragment.Slice(14));
            Data = fragment.Slice(WireFormat.FragmentHeaderSize);
        }
    }
}
