namespace ACE.Networking.Client.Protocol
{
    /// <summary>
    /// Why a received datagram was not acted on
    /// </summary>
    public enum DropReason
    {
        None,

        /// <summary>
        /// Its lengths don't add up, or it has flags that nobody sends.
        /// </summary>
        Malformed,

        /// <summary>
        /// It needs a connection, and there isn't one.
        /// </summary>
        NotConnected,

        /// <summary>
        /// It carries another server's id, or another connection's iteration.
        /// </summary>
        OtherConnection,

        BadChecksum,

        /// <summary>
        /// A packet that has arrived already, or a connect request for the connection that exists already.
        /// </summary>
        Duplicate,

        /// <summary>
        /// Its sequence is too far ahead, or too many packets are missing already.
        /// </summary>
        SequenceOutOfRange
    }
}
