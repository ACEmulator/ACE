namespace ACE.Networking.Client
{
    /// <summary>
    /// Counters and gauges of one connection, read at one moment
    /// </summary>
    public readonly record struct ClientConnectionStatistics(
        long DatagramsSent,
        long DatagramsReceived,
        long DatagramsDropped,
        long ChecksumFailures,
        long SimulatedLosses,
        long PacketsResent,
        int UnacknowledgedPackets,
        int PartialMessages,
        float? RoundTripTime);
}
