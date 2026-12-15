namespace ACE.Networking.Client.Protocol
{
    /// <summary>
    /// The retail client's timings, in seconds unless named otherwise
    /// </summary>
    public static class RetailTiming
    {
        /// <summary>
        /// retail: ClientNet::LogonUseTime
        /// </summary>
        public const double LoginRequestInterval = 2.0;

        /// <summary>
        /// retail: ClientNet::LogonUseTime
        /// </summary>
        public const int LoginRequestAttempts = 20;

        /// <summary>
        /// retail: ClientNet::ProcessConnection, state 4
        /// </summary>
        public const double ConnectResponseInterval = 0.333333333;

        /// <summary>
        /// retail: SharedNet::EnqueuePak
        /// </summary>
        public const double AckInterval = 2.0;

        /// <summary>
        /// retail: SharedNet::EnqueueNaks
        /// </summary>
        public const double RetransmitRequestInterval = 0.6;

        /// <summary>
        /// retail: ReceiverData::GetNaks. Captures show 114 in a full request.
        /// </summary>
        public const int MaxRetransmitRequestIds = 114;

        /// <summary>
        /// retail: FlowQueue::Empty
        /// </summary>
        public const double LocalInterval = 0.5;

        /// <summary>
        /// TimeSync and EchoRequest are queued every this many intervals.<para />
        /// retail: ClientFlowQueue::IncrementLocalInterval
        /// </summary>
        public const int TimeSyncIntervals = 6;

        /// <summary>
        /// A command goes to the second port every this many intervals.<para />
        /// retail: ClientFlowQueue::IncrementLocalInterval
        /// </summary>
        public const int KeepAliveIntervals = 220;

        /// <summary>
        /// retail: ClientNet::ProcessConnection
        /// </summary>
        public const double ReceiveTimeout = 140.0;
    }
}
