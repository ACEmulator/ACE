using System;
using System.Buffers.Binary;

using ACE.Common.Cryptography;

namespace ACE.Server.Network
{
    /// <summary>
    /// An outbound packet as the bytes of its datagram.<para />
    /// The body is written when the packet is made. The header is written by the first send, which is when a packet gets its sequence, its time and its key.<para />
    /// After that send nothing writes to Data again, so the thread that answers a request for retransmission can read it while another thread sends.
    /// </summary>
    internal sealed class WirePacket
    {
        /// <summary>
        /// The whole datagram: PacketHeader.HeaderSize bytes for the header, then the optional headers and the fragments
        /// </summary>
        public readonly byte[] Data;

        public readonly PacketHeaderFlags Flags;

        /// <summary>
        /// The Hash32 of the optional headers plus, for each fragment, the Hash32 of its header and the Hash32 of its data
        /// </summary>
        public readonly uint PayloadChecksum;

        /// <summary>
        /// PayloadChecksum ^ the key that the packet took at its first send. For a packet without an encrypted checksum it is PayloadChecksum.<para />
        /// A retransmission makes its checksum from this: it must not take a new key.
        /// </summary>
        public uint KeyedPayloadChecksum;

        public uint Sequence;

        /// <summary>
        /// PacketHeader.Time, the low 16 bits of the server's time at the first send
        /// </summary>
        public ushort Time;

        public WirePacket(byte[] data, PacketHeaderFlags flags, uint payloadChecksum)
        {
            Data = data;
            Flags = flags;
            PayloadChecksum = payloadChecksum;
        }

        /// <summary>
        /// Writes the header, with its checksum, over the first bytes of datagram: Data itself, or a copy of it for a retransmission.
        /// </summary>
        public void WriteHeader(Span<byte> datagram, PacketHeaderFlags flags, ushort id, ushort iteration)
        {
            var header = datagram.Slice(0, PacketHeader.HeaderSize);

            BinaryPrimitives.WriteUInt32LittleEndian(header, Sequence);
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4), (uint)flags);
            // As in PacketHeader.CalculateHash32: the header is hashed with this value where its checksum goes
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8), 0xBADD70DD);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(12), id);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(14), Time);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(16), (ushort)(Data.Length - PacketHeader.HeaderSize));
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(18), iteration);

            var headerChecksum = Hash32.Calculate(header, PacketHeader.HeaderSize);

            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8), headerChecksum + KeyedPayloadChecksum);
        }

        public override string ToString()
        {
            return $">>> Seq: {Sequence} Size: {Data.Length - PacketHeader.HeaderSize} {PacketHeaderFlagsUtil.UnfoldFlags(Flags)}".TrimEnd();
        }
    }
}
