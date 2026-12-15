using System;
using System.Buffers.Binary;
using System.Diagnostics;

using ACE.Common.Cryptography;

namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// Builds one datagram in a caller's buffer.<para />
    /// Add the optional headers in ascending flag order, then the fragments. Then call <see cref="Finish"/>,
    /// or keep <see cref="Flags"/> and <see cref="PayloadChecksum"/> and call <see cref="WriteHeader"/> when the packet is sent.<para />
    /// A write that doesn't fit in <see cref="Remaining"/> throws.<para />
    /// The spans that it is given are copied, and marked scoped so that they may be on the stack.
    /// </summary>
    public ref struct PacketWriter
    {
        private readonly Span<byte> buffer;
        private int length;
        private int fragmentsStart;

        /// <param name="buffer">Where the datagram goes. Its first <see cref="WireFormat.HeaderSize"/> bytes are left for the header.</param>
        public PacketWriter(Span<byte> buffer)
        {
            this.buffer = buffer.Length > WireFormat.MaxDatagramSize ? buffer.Slice(0, WireFormat.MaxDatagramSize) : buffer;
            length = WireFormat.HeaderSize;
            fragmentsStart = 0;
            Flags = PacketHeaderFlags.None;
            PayloadChecksum = 0;
        }

        /// <summary>
        /// BlobFragments, and the flags of the optional headers written so far
        /// </summary>
        public PacketHeaderFlags Flags { get; private set; }

        /// <summary>
        /// Sum of the checksums of each optional header, each fragment header and each fragment's data written so far
        /// </summary>
        public uint PayloadChecksum { get; private set; }

        /// <summary>
        /// The length of the datagram so far, with the header
        /// </summary>
        public readonly int Length => length;

        public readonly int PayloadLength => length - WireFormat.HeaderSize;

        /// <summary>
        /// How many more bytes fit in the datagram
        /// </summary>
        public readonly int Remaining => buffer.Length - length;

        /// <summary>
        /// The fragments written so far, headers included
        /// </summary>
        public readonly ReadOnlySpan<byte> Fragments => fragmentsStart == 0 ? default : buffer.Slice(fragmentsStart, length - fragmentsStart);

        public void WriteServerSwitch(uint sequence, uint type)
        {
            var bytes = Begin(PacketHeaderFlags.ServerSwitch, WireFormat.ServerSwitchSize);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, sequence);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(4), type);
            End(bytes);
        }

        /// <param name="referral">The cookie, the address and the id of the server to connect to next: 32 bytes</param>
        public void WriteReferral(scoped ReadOnlySpan<byte> referral)
        {
            Debug.Assert(referral.Length == WireFormat.ReferralSize);

            var bytes = Begin(PacketHeaderFlags.Referral, referral.Length);
            referral.CopyTo(bytes);
            End(bytes);
        }

        public void WriteRetransmitRequest(scoped ReadOnlySpan<uint> sequences)
        {
            WriteSequenceList(PacketHeaderFlags.RequestRetransmit, sequences);
        }

        public void WriteRetransmitReject(scoped ReadOnlySpan<uint> sequences)
        {
            WriteSequenceList(PacketHeaderFlags.RejectRetransmit, sequences);
        }

        /// <param name="sequence">The highest packet sequence received</param>
        public void WriteAck(uint sequence)
        {
            var bytes = Begin(PacketHeaderFlags.AckSequence, WireFormat.AckSequenceSize);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, sequence);
            End(bytes);
        }

        /// <summary>
        /// The empty header that a client sends when it logs off.<para />
        /// retail: ClientNet::LogOffServer
        /// </summary>
        public void WriteDisconnect()
        {
            End(Begin(PacketHeaderFlags.Disconnect, 0));
        }

        /// <summary>
        /// The login header takes the rest of its packet, so nothing else can be added.
        /// </summary>
        public void WriteLoginRequest(scoped ReadOnlySpan<byte> loginRequest)
        {
            Debug.Assert(Flags == PacketHeaderFlags.None);

            var bytes = Begin(PacketHeaderFlags.LoginRequest, loginRequest.Length);
            loginRequest.CopyTo(bytes);
            End(bytes);
        }

        public void WriteWorldLoginRequest(ulong cookie)
        {
            var bytes = Begin(PacketHeaderFlags.WorldLoginRequest, WireFormat.WorldLoginRequestSize);
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, cookie);
            End(bytes);
        }

        /// <param name="connectRequest">The server's time, the cookie, the client's id and both seeds: 32 bytes</param>
        public void WriteConnectRequest(scoped ReadOnlySpan<byte> connectRequest)
        {
            Debug.Assert(connectRequest.Length == WireFormat.ConnectRequestSize);

            var bytes = Begin(PacketHeaderFlags.ConnectRequest, connectRequest.Length);
            connectRequest.CopyTo(bytes);
            End(bytes);
        }

        public void WriteConnectResponse(ulong cookie)
        {
            var bytes = Begin(PacketHeaderFlags.ConnectResponse, WireFormat.ConnectResponseSize);
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, cookie);
            End(bytes);
        }

        public void WriteNetError(uint stringId, uint tableId)
        {
            WriteNetError(PacketHeaderFlags.NetError, stringId, tableId);
        }

        public void WriteNetErrorDisconnect(uint stringId, uint tableId)
        {
            WriteNetError(PacketHeaderFlags.NetErrorDisconnect, stringId, tableId);
        }

        public void WriteCommand(uint command, uint parameter)
        {
            var bytes = Begin(PacketHeaderFlags.CICMDCommand, WireFormat.CICMDCommandSize);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, command);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(4), parameter);
            End(bytes);
        }

        public void WriteTimeSync(double time)
        {
            var bytes = Begin(PacketHeaderFlags.TimeSync, WireFormat.TimeSyncSize);
            BinaryPrimitives.WriteDoubleLittleEndian(bytes, time);
            End(bytes);
        }

        public void WriteEchoRequest(float time)
        {
            var bytes = Begin(PacketHeaderFlags.EchoRequest, WireFormat.EchoRequestSize);
            BinaryPrimitives.WriteSingleLittleEndian(bytes, time);
            End(bytes);
        }

        /// <summary>
        /// Answers an echo request with the time that it carried, and with how long the answer waited before it was sent.
        /// </summary>
        public void WriteEchoResponse(float requestTime, float holdingTime)
        {
            var bytes = Begin(PacketHeaderFlags.EchoResponse, WireFormat.EchoResponseSize);
            BinaryPrimitives.WriteSingleLittleEndian(bytes, requestTime);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.Slice(4), holdingTime);
            End(bytes);
        }

        public void WriteFlow(uint bytesReceived, ushort interval)
        {
            var bytes = Begin(PacketHeaderFlags.Flow, WireFormat.FlowSize);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, bytesReceived);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.Slice(4), interval);
            End(bytes);
        }

        /// <param name="sequence">The message's sequence number</param>
        /// <param name="count">How many fragments the message has</param>
        /// <param name="index">Which of the message's fragments this one is, from 0</param>
        public void WriteFragment(uint sequence, uint id, ushort count, ushort index, ushort queue, scoped ReadOnlySpan<byte> data)
        {
            Debug.Assert(data.Length <= WireFormat.MaxFragmentDataSize);

            var size = WireFormat.FragmentHeaderSize + data.Length;
            var bytes = BeginFragments(size);

            var header = bytes.Slice(0, WireFormat.FragmentHeaderSize);
            BinaryPrimitives.WriteUInt32LittleEndian(header, sequence);
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4), id);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(8), count);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(10), (ushort)size);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(12), index);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(14), queue);

            data.CopyTo(bytes.Slice(WireFormat.FragmentHeaderSize));

            // A fragment's header and its data are summed separately
            PayloadChecksum += Hash32.Calculate(header) + Hash32.Calculate(data);
        }

        /// <summary>
        /// Adds fragments exactly as an earlier packet carried them, for a resend.
        /// </summary>
        /// <param name="fragments">Whole fragments, one behind the other</param>
        public void WriteFragments(scoped ReadOnlySpan<byte> fragments)
        {
            fragments.CopyTo(BeginFragments(fragments.Length));

            while (fragments.Length > 0)
            {
                var size = (int)BinaryPrimitives.ReadUInt16LittleEndian(fragments.Slice(10));

                PayloadChecksum += Hash32.Calculate(fragments.Slice(0, WireFormat.FragmentHeaderSize));
                PayloadChecksum += Hash32.Calculate(fragments.Slice(WireFormat.FragmentHeaderSize, size - WireFormat.FragmentHeaderSize));

                fragments = fragments.Slice(size);
            }
        }

        /// <summary>
        /// Writes the header with its checksum, and returns the length of the datagram.<para />
        /// With a <paramref name="checksumKey"/> the checksum is encrypted.
        /// </summary>
        public int Finish(uint sequence, ushort id, ushort time, ushort iteration, uint? checksumKey = null, bool retransmission = false)
        {
            if (checksumKey.HasValue)
                Flags |= PacketHeaderFlags.EncryptedChecksum;

            if (retransmission)
                Flags |= PacketHeaderFlags.Retransmission;

            WriteHeader(buffer.Slice(0, length), sequence, Flags, id, time, iteration, PayloadChecksum ^ (checksumKey ?? 0));

            return length;
        }

        /// <summary>
        /// Writes the header, with its checksum, over the first bytes of a datagram whose payload is already there.<para />
        /// For a sender that gives a packet its sequence, its time and its key only when it sends it, and for a retransmission, which changes nothing but the header.
        /// </summary>
        /// <param name="datagram">The whole datagram, at its final length</param>
        /// <param name="keyedPayloadChecksum">
        /// The checksum of the payload. For an encrypted checksum, that xor the packet's key.<para />
        /// retail: only the payload's checksum is encrypted (FlowQueue::TransmitNewPackets)
        /// </param>
        public static void WriteHeader(Span<byte> datagram, uint sequence, PacketHeaderFlags flags, ushort id, ushort time, ushort iteration, uint keyedPayloadChecksum)
        {
            var header = datagram.Slice(0, WireFormat.HeaderSize);

            BinaryPrimitives.WriteUInt32LittleEndian(header, sequence);
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4), (uint)flags);
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8), WireFormat.HeaderChecksumSeed);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(12), id);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(14), time);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(16), (ushort)(datagram.Length - WireFormat.HeaderSize));
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(18), iteration);

            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8), Hash32.Calculate(header) + keyedPayloadChecksum);
        }

        /// <summary>
        /// Marks a finished datagram as sent again. Everything else stays as it is: the sequence, the time, and the payload with its key.
        /// </summary>
        public static void SetRetransmission(Span<byte> datagram)
        {
            var header = datagram.Slice(0, WireFormat.HeaderSize);

            var sequence = BinaryPrimitives.ReadUInt32LittleEndian(header);
            var flags = (PacketHeaderFlags)BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(4));
            var checksum = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(8));
            var id = BinaryPrimitives.ReadUInt16LittleEndian(header.Slice(12));
            var time = BinaryPrimitives.ReadUInt16LittleEndian(header.Slice(14));
            var iteration = BinaryPrimitives.ReadUInt16LittleEndian(header.Slice(18));

            // The header's part of the checksum changes with the flag, and the payload's part is what is left of the old one
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8), WireFormat.HeaderChecksumSeed);

            var keyedPayloadChecksum = checksum - Hash32.Calculate(header);

            WriteHeader(datagram, sequence, flags | PacketHeaderFlags.Retransmission, id, time, iteration, keyedPayloadChecksum);
        }

        private void WriteNetError(PacketHeaderFlags flag, uint stringId, uint tableId)
        {
            var bytes = Begin(flag, WireFormat.NetErrorSize);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, stringId);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(4), tableId);
            End(bytes);
        }

        private void WriteSequenceList(PacketHeaderFlags flag, scoped ReadOnlySpan<uint> sequences)
        {
            var bytes = Begin(flag, sizeof(uint) + sequences.Length * sizeof(uint));

            BinaryPrimitives.WriteUInt32LittleEndian(bytes, (uint)sequences.Length);

            for (var i = 0; i < sequences.Length; i++)
                BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(sizeof(uint) + i * sizeof(uint)), sequences[i]);

            End(bytes);
        }

        private Span<byte> Begin(PacketHeaderFlags flag, int size)
        {
            Debug.Assert(fragmentsStart == 0, "Optional headers come before fragments.");
            Debug.Assert((uint)flag > (uint)Flags, "Optional headers go in ascending flag order.");

            var bytes = buffer.Slice(length, size);

            Flags |= flag;
            length += size;

            return bytes;
        }

        /// <summary>
        /// retail: each optional header is summed on its own (NetPacket::AddOptionalHeader)
        /// </summary>
        private void End(Span<byte> bytes)
        {
            PayloadChecksum += Hash32.Calculate(bytes);
        }

        private Span<byte> BeginFragments(int size)
        {
            var bytes = buffer.Slice(length, size);

            if (fragmentsStart == 0)
                fragmentsStart = length;

            Flags |= PacketHeaderFlags.BlobFragments;
            length += size;

            return bytes;
        }
    }
}
