using System;
using System.Buffers.Binary;

namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// The packet sequence numbers of a request for retransmission, or of a rejection of one, as they sit in a received packet.
    /// </summary>
    public readonly ref struct SequenceList
    {
        private readonly ReadOnlySpan<byte> sequences;

        /// <param name="sequences">The sequence numbers, 4 bytes each, without their count</param>
        public SequenceList(ReadOnlySpan<byte> sequences)
        {
            this.sequences = sequences;
        }

        public int Count => sequences.Length / sizeof(uint);

        public uint this[int index] => BinaryPrimitives.ReadUInt32LittleEndian(sequences.Slice(index * sizeof(uint), sizeof(uint)));
    }
}
