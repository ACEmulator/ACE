namespace ACE.Networking.Common.Packets
{
    public class PacketInboundWorldLoginRequest
    {
        public ulong ConnectionKey { get; }

        public PacketInboundWorldLoginRequest(ClientPacket packet)
        {
            ConnectionKey = packet.DataReader.ReadUInt64();
        }
    }
}
