namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// Sizes and layout of a datagram: a 20-byte header, optional headers in ascending flag order, then fragments.
    /// </summary>
    public static class WireFormat
    {
        public const int HeaderSize = 20;

        /// <summary>
        /// Most bytes that a sender puts behind the header.<para />
        /// retail: FlowQueue::CoalesceData (0x1D0)
        /// </summary>
        public const int MaxPayloadSize = 464;

        public const int MaxDatagramSize = HeaderSize + MaxPayloadSize;

        public const int FragmentHeaderSize = 16;

        /// <summary>
        /// retail: NetBlob::Fragmentize (0x1C0)
        /// </summary>
        public const int MaxFragmentDataSize = 448;

        /// <summary>
        /// A fragment with its header.<para />
        /// retail: BlobFrag validity is 0x10 &lt;= blobFragSize &lt;= 0x1D0
        /// </summary>
        public const int MaxFragmentSize = FragmentHeaderSize + MaxFragmentDataSize;

        /// <summary>
        /// Most sequence numbers in one request for retransmission, or in one rejection of it. With their count they fill a packet.<para />
        /// retail: CSeqIDListHeader m_IDs[115]
        /// </summary>
        public const int MaxSequenceListCount = (MaxPayloadSize - sizeof(uint)) / sizeof(uint);

        /// <summary>
        /// Stands in for the checksum field while the header is summed.<para />
        /// retail: SharedNet::ChecksumHeader
        /// </summary>
        public const uint HeaderChecksumSeed = 0xBADD70DD;

        /// <summary>
        /// Every flag that a client or a server sends
        /// </summary>
        public const PacketHeaderFlags KnownFlags =
            PacketHeaderFlags.Retransmission | PacketHeaderFlags.EncryptedChecksum | PacketHeaderFlags.BlobFragments |
            PacketHeaderFlags.ServerSwitch | PacketHeaderFlags.LogonServerAddr | PacketHeaderFlags.EmptyHeader1 |
            PacketHeaderFlags.Referral | PacketHeaderFlags.RequestRetransmit | PacketHeaderFlags.RejectRetransmit |
            PacketHeaderFlags.AckSequence | PacketHeaderFlags.Disconnect | PacketHeaderFlags.LoginRequest |
            PacketHeaderFlags.WorldLoginRequest | PacketHeaderFlags.ConnectRequest | PacketHeaderFlags.ConnectResponse |
            PacketHeaderFlags.NetError | PacketHeaderFlags.NetErrorDisconnect | PacketHeaderFlags.CICMDCommand |
            PacketHeaderFlags.TimeSync | PacketHeaderFlags.EchoRequest | PacketHeaderFlags.EchoResponse | PacketHeaderFlags.Flow;

        // Sizes of the optional headers that have a fixed size
        public const int ServerSwitchSize = 8;
        public const int LogonServerAddrSize = 16;
        public const int ReferralSize = 32;
        public const int AckSequenceSize = 4;
        public const int WorldLoginRequestSize = 8;
        public const int ConnectRequestSize = 32;
        public const int ConnectResponseSize = 8;
        public const int NetErrorSize = 8;
        public const int CICMDCommandSize = 8;
        public const int TimeSyncSize = 8;
        public const int EchoRequestSize = 4;
        public const int EchoResponseSize = 8;
        public const int FlowSize = 6;

        /// <summary>
        /// A message is for one of the queues 1 to 11. The client drops one for any other.<para />
        /// retail: PacketController::AddReceivedBlobToQueue
        /// </summary>
        public const ushort QueueCount = 12;

        /// <summary>
        /// True when sequence number <paramref name="a"/> comes after <paramref name="b"/>, allowing for wraparound.
        /// </summary>
        public static bool IsNewer(uint a, uint b)
        {
            return (int)(a - b) > 0;
        }
    }
}
