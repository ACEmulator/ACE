using System.Collections.Generic;
using System.IO;

namespace ACE.Networking.Common
{
    public abstract class Packet
    {
        public PacketHeader Header { get; } = new PacketHeader();
        public MemoryStream Data { get; set; }
        public List<PacketFragment> Fragments { get; } = new List<PacketFragment>();
    }
}
