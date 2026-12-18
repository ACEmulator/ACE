namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// One UDP datagram from a capture file.
    /// </summary>
    internal sealed class CapturedDatagram
    {
        public ushort SourcePort;
        public ushort DestinationPort;
        public byte[] Payload;
    }
}
