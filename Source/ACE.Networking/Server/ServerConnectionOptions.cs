namespace ACE.Networking.Server
{
    /// <summary>
    /// The timings and limits of a server's connections. One instance serves all of them.
    /// </summary>
    public sealed class ServerConnectionOptions
    {
        /// <summary>
        /// The iteration in the header of the server's packets
        /// </summary>
        public ushort Iteration { get; set; } = 1;

        /// <summary>
        /// Seconds between two acknowledgements of the client's packets
        /// </summary>
        public double AckInterval { get; set; } = 2.0;

        /// <summary>
        /// Seconds between two requests for the client's packets that are missing
        /// </summary>
        public double RetransmitRequestInterval { get; set; } = 1.0;

        /// <summary>
        /// Seconds between two packets that tell the client the server's time
        /// </summary>
        public double TimeSyncInterval { get; set; } = 20.0;

        /// <summary>
        /// Seconds that messages wait after the last send, so that those of one moment share packets
        /// </summary>
        public double MinSendInterval { get; set; } = 0.005;

        /// <summary>
        /// Seconds without a valid packet from the client after which a connection that has not finished its handshake is closed
        /// </summary>
        public double HandshakeTimeout { get; set; } = 15.0;

        /// <summary>
        /// Seconds without a valid packet from the client after which a connection is closed.
        /// The retail client sends something at least every two seconds.
        /// </summary>
        public double ReceiveTimeout { get; set; } = 60.0;

        /// <summary>
        /// Seconds for which a packet that the client has not acknowledged can be sent again
        /// </summary>
        public double SentPacketRetention { get; set; } = 120.0;

        /// <summary>
        /// The most bytes of packets that are kept for sending again
        /// </summary>
        public int MaxSentBytes { get; set; } = 4 * 1024 * 1024;

        /// <summary>
        /// How far ahead of the others a client's packet may be
        /// </summary>
        public int MaxSequenceGap { get; set; } = 256;

        /// <summary>
        /// How many of a client's packets may be missing at a time
        /// </summary>
        public int MaxMissingPackets { get; set; } = 256;

        /// <summary>
        /// The most fragments that one message from a client may have. A fragment carries up to 448 bytes.
        /// </summary>
        public int MaxMessageFragments { get; set; } = 64;

        /// <summary>
        /// The most fragments that a client's unfinished messages may have together
        /// </summary>
        public int MaxHeldFragments { get; set; } = 256;

        /// <summary>
        /// The most bytes of a client's messages that wait for an earlier message
        /// </summary>
        public int MaxHeldMessageBytes { get; set; } = 256 * 1024;

        /// <summary>
        /// The most messages from a client that wait for an earlier message. A message can be empty, so the bytes alone are no limit.
        /// </summary>
        public int MaxHeldMessages { get; set; } = 4096;

        /// <summary>
        /// The size that each of a connection's two buffers for messages waiting to be sent goes back to, half a minute after a burst
        /// </summary>
        public int RetainedSendQueueBytes { get; set; } = 8 * 1024;

        /// <summary>
        /// The size that a connection's buffer of sent packets goes back to, half a minute after a burst that the client has acknowledged.<para />
        /// In captures, a retail server held less than 4 KB of sent packets for a client in 92 of 100 half minutes, and 165 KB at the most.
        /// </summary>
        public int RetainedSentBytes { get; set; } = 16 * 1024;
    }
}
