namespace ACE.Networking.Common.Packets
{
    public class PacketInboundConnectResponse
    {
        public ulong Check { get; }

        public PacketInboundConnectResponse(ClientPacket packet)
        {
            Check = packet.DataReader.ReadUInt64();
        }
    }
}
