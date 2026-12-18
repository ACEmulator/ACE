using System;
using System.Buffers.Binary;

using ACE.Common.Cryptography;

namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// A parsed view over one received datagram.<para />
    /// It reads every optional header that a client or a server sends. It holds no copy of the data: its spans point into the datagram.
    /// </summary>
    public ref struct InboundPacket
    {
        public uint Sequence;
        public PacketHeaderFlags Flags;
        public uint Checksum;

        /// <summary>
        /// Tells the receiver which of its connections the packet belongs to.
        /// A client writes the id that the connect request gave it, and a server writes its own id.<para />
        /// retail: ProtoHeader recID_
        /// </summary>
        public ushort Id;

        /// <summary>
        /// retail: ProtoHeader interval_
        /// </summary>
        public ushort Time;

        /// <summary>
        /// The number of bytes behind the header
        /// </summary>
        public ushort Size;

        public ushort Iteration;

        /// <summary>
        /// Checksum of the header with <see cref="WireFormat.HeaderChecksumSeed"/> in place of the checksum field
        /// </summary>
        public uint HeaderChecksum;

        /// <summary>
        /// Sum of the checksums of each optional header, each fragment header and each fragment's data
        /// </summary>
        public uint PayloadChecksum;

        public uint ServerSwitchSequence;
        public uint ServerSwitchType;

        /// <summary>
        /// A sockaddr_in: 16 bytes
        /// </summary>
        public ReadOnlySpan<byte> LogonServerAddr;

        /// <summary>
        /// The cookie, the address and the id of the server to connect to next: 32 bytes
        /// </summary>
        public ReadOnlySpan<byte> Referral;

        /// <summary>
        /// The packets that the sender wants again
        /// </summary>
        public SequenceList RetransmitRequest;

        /// <summary>
        /// The packets that the sender can't send again
        /// </summary>
        public SequenceList RetransmitReject;

        /// <summary>
        /// The highest packet sequence that the sender has received
        /// </summary>
        public uint AckSequence;

        /// <summary>
        /// The login header takes the rest of its packet
        /// </summary>
        public ReadOnlySpan<byte> LoginRequest;

        public ulong WorldLoginRequest;

        /// <summary>
        /// The server's time, the cookie, the client's id and both seeds: 32 bytes
        /// </summary>
        public ReadOnlySpan<byte> ConnectRequest;

        public ulong ConnectResponse;

        public uint NetErrorStringId;
        public uint NetErrorTableId;

        public uint NetErrorDisconnectStringId;
        public uint NetErrorDisconnectTableId;

        public uint Command;
        public uint CommandParameter;

        public double TimeSync;

        public float EchoRequestTime;

        /// <summary>
        /// The time that the echo request carried
        /// </summary>
        public float EchoResponseTime;

        /// <summary>
        /// How long the answer waited before it was sent
        /// </summary>
        public float EchoResponseHoldingTime;

        public uint FlowBytes;
        public ushort FlowInterval;

        /// <summary>
        /// Every fragment, headers included
        /// </summary>
        public ReadOnlySpan<byte> Fragments;

        public readonly bool IsPlainChecksumValid => HeaderChecksum + PayloadChecksum == Checksum;

        /// <summary>
        /// The key that an encrypted checksum was made with, if the packet is intact
        /// </summary>
        public readonly uint ChecksumKey => (Checksum - HeaderChecksum) ^ PayloadChecksum;

        /// <summary>
        /// True when the packet has any of the flags
        /// </summary>
        public readonly bool Has(PacketHeaderFlags flags)
        {
            return (Flags & flags) != 0;
        }

        public readonly FragmentEnumerator GetFragments()
        {
            return new FragmentEnumerator(Fragments);
        }

        /// <summary>
        /// Parses a datagram.<para />
        /// Returns false when its lengths don't add up, or when it has a flag that nobody sends. Such a packet is to be dropped.<para />
        /// The checksum is computed but not judged, because an encrypted one needs the connection's key.
        /// </summary>
        public static bool TryParse(ReadOnlySpan<byte> datagram, out InboundPacket packet)
        {
            packet = default;

            if (datagram.Length < WireFormat.HeaderSize)
                return false;

            packet.Sequence = BinaryPrimitives.ReadUInt32LittleEndian(datagram);
            packet.Flags = (PacketHeaderFlags)BinaryPrimitives.ReadUInt32LittleEndian(datagram.Slice(4));
            packet.Checksum = BinaryPrimitives.ReadUInt32LittleEndian(datagram.Slice(8));
            packet.Id = BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(12));
            packet.Time = BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(14));
            packet.Size = BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(16));
            packet.Iteration = BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(18));

            if (packet.Size != datagram.Length - WireFormat.HeaderSize || (packet.Flags & ~WireFormat.KnownFlags) != 0)
                return false;

            Span<byte> header = stackalloc byte[WireFormat.HeaderSize];
            datagram.Slice(0, WireFormat.HeaderSize).CopyTo(header);
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8), WireFormat.HeaderChecksumSeed);
            packet.HeaderChecksum = Hash32.Calculate(header);

            var reader = new PayloadReader(datagram.Slice(WireFormat.HeaderSize));
            ReadOnlySpan<byte> bytes;

            // Optional headers, in ascending flag order. EmptyHeader1 and Disconnect have no bytes.

            if (packet.Has(PacketHeaderFlags.ServerSwitch))
            {
                if (!reader.TryTake(WireFormat.ServerSwitchSize, out bytes))
                    return false;

                packet.ServerSwitchSequence = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                packet.ServerSwitchType = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(4));
            }

            if (packet.Has(PacketHeaderFlags.LogonServerAddr) && !reader.TryTake(WireFormat.LogonServerAddrSize, out packet.LogonServerAddr))
                return false;

            if (packet.Has(PacketHeaderFlags.Referral) && !reader.TryTake(WireFormat.ReferralSize, out packet.Referral))
                return false;

            if (packet.Has(PacketHeaderFlags.RequestRetransmit) && !reader.TryTakeSequenceList(out packet.RetransmitRequest))
                return false;

            if (packet.Has(PacketHeaderFlags.RejectRetransmit) && !reader.TryTakeSequenceList(out packet.RetransmitReject))
                return false;

            if (packet.Has(PacketHeaderFlags.AckSequence))
            {
                if (!reader.TryTake(WireFormat.AckSequenceSize, out bytes))
                    return false;

                packet.AckSequence = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            }

            if (packet.Has(PacketHeaderFlags.LoginRequest) && !reader.TryTake(reader.Remaining, out packet.LoginRequest))
                return false;

            if (packet.Has(PacketHeaderFlags.WorldLoginRequest))
            {
                if (!reader.TryTake(WireFormat.WorldLoginRequestSize, out bytes))
                    return false;

                packet.WorldLoginRequest = BinaryPrimitives.ReadUInt64LittleEndian(bytes);
            }

            if (packet.Has(PacketHeaderFlags.ConnectRequest) && !reader.TryTake(WireFormat.ConnectRequestSize, out packet.ConnectRequest))
                return false;

            if (packet.Has(PacketHeaderFlags.ConnectResponse))
            {
                if (!reader.TryTake(WireFormat.ConnectResponseSize, out bytes))
                    return false;

                packet.ConnectResponse = BinaryPrimitives.ReadUInt64LittleEndian(bytes);
            }

            if (packet.Has(PacketHeaderFlags.NetError))
            {
                if (!reader.TryTake(WireFormat.NetErrorSize, out bytes))
                    return false;

                packet.NetErrorStringId = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                packet.NetErrorTableId = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(4));
            }

            if (packet.Has(PacketHeaderFlags.NetErrorDisconnect))
            {
                if (!reader.TryTake(WireFormat.NetErrorSize, out bytes))
                    return false;

                packet.NetErrorDisconnectStringId = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                packet.NetErrorDisconnectTableId = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(4));
            }

            if (packet.Has(PacketHeaderFlags.CICMDCommand))
            {
                if (!reader.TryTake(WireFormat.CICMDCommandSize, out bytes))
                    return false;

                packet.Command = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                packet.CommandParameter = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(4));
            }

            if (packet.Has(PacketHeaderFlags.TimeSync))
            {
                if (!reader.TryTake(WireFormat.TimeSyncSize, out bytes))
                    return false;

                packet.TimeSync = BinaryPrimitives.ReadDoubleLittleEndian(bytes);
            }

            if (packet.Has(PacketHeaderFlags.EchoRequest))
            {
                if (!reader.TryTake(WireFormat.EchoRequestSize, out bytes))
                    return false;

                packet.EchoRequestTime = BinaryPrimitives.ReadSingleLittleEndian(bytes);
            }

            if (packet.Has(PacketHeaderFlags.EchoResponse))
            {
                if (!reader.TryTake(WireFormat.EchoResponseSize, out bytes))
                    return false;

                packet.EchoResponseTime = BinaryPrimitives.ReadSingleLittleEndian(bytes);
                packet.EchoResponseHoldingTime = BinaryPrimitives.ReadSingleLittleEndian(bytes.Slice(4));
            }

            if (packet.Has(PacketHeaderFlags.Flow))
            {
                if (!reader.TryTake(WireFormat.FlowSize, out bytes))
                    return false;

                packet.FlowBytes = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                packet.FlowInterval = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(4));
            }

            if (packet.Has(PacketHeaderFlags.BlobFragments) && !reader.TryTakeFragments(out packet.Fragments))
                return false;

            packet.PayloadChecksum = reader.Checksum;

            return reader.Remaining == 0;
        }

        /// <summary>
        /// Walks the bytes behind the header, and adds up the payload checksum as it goes.
        /// </summary>
        private ref struct PayloadReader
        {
            private readonly ReadOnlySpan<byte> payload;
            private int offset;

            public PayloadReader(ReadOnlySpan<byte> payload)
            {
                this.payload = payload;
                offset = 0;
                Checksum = 0;
            }

            public uint Checksum { get; private set; }

            public readonly int Remaining => payload.Length - offset;

            /// <summary>
            /// Takes one optional header.<para />
            /// retail: each is summed on its own (NetPacket::AddOptionalHeader)
            /// </summary>
            public bool TryTake(int size, out ReadOnlySpan<byte> bytes)
            {
                if (size > Remaining)
                {
                    bytes = default;
                    return false;
                }

                bytes = payload.Slice(offset, size);
                offset += size;
                Checksum += Hash32.Calculate(bytes);

                return true;
            }

            /// <summary>
            /// Takes a count and that many sequence numbers. The count is in the checksum, but not in the list.
            /// </summary>
            public bool TryTakeSequenceList(out SequenceList sequences)
            {
                sequences = default;

                if (Remaining < sizeof(uint))
                    return false;

                var count = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(offset));

                if (count > (uint)(Remaining - sizeof(uint)) / sizeof(uint))
                    return false;

                if (!TryTake(sizeof(uint) + (int)count * sizeof(uint), out var bytes))
                    return false;

                sequences = new SequenceList(bytes.Slice(sizeof(uint)));

                return true;
            }

            /// <summary>
            /// Takes every remaining byte as fragments, and checks that their sizes add up. There must be one fragment at the least.
            /// </summary>
            public bool TryTakeFragments(out ReadOnlySpan<byte> fragments)
            {
                fragments = payload.Slice(offset);

                if (Remaining == 0)
                    return false;

                while (Remaining > 0)
                {
                    if (Remaining < WireFormat.FragmentHeaderSize)
                        return false;

                    var size = (int)BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(offset + 10));

                    if (size < WireFormat.FragmentHeaderSize || size > WireFormat.MaxFragmentSize || size > Remaining)
                        return false;

                    // A fragment's header and its data are summed separately
                    Checksum += Hash32.Calculate(payload.Slice(offset, WireFormat.FragmentHeaderSize));
                    Checksum += Hash32.Calculate(payload.Slice(offset + WireFormat.FragmentHeaderSize, size - WireFormat.FragmentHeaderSize));

                    offset += size;
                }

                return true;
            }
        }
    }
}
