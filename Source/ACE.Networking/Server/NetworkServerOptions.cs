using System.Net;

namespace ACE.Networking.Server
{
    public sealed class NetworkServerOptions
    {
        /// <summary>
        /// The local address that the server listens on
        /// </summary>
        public IPAddress Address { get; set; } = IPAddress.Any;

        /// <summary>
        /// The first of the server's two ports. The second is the one after it.
        /// </summary>
        public int Port { get; set; } = 9000;

        /// <summary>
        /// The id in the header of the server's packets
        /// </summary>
        public ushort ServerId { get; set; } = 0x0B;

        /// <summary>
        /// The most clients at a time, logged in or on their way. A client's id is its place among them, so 65,536 is the most there can be.
        /// </summary>
        public int MaxConnections { get; set; } = 1024;

        /// <summary>
        /// Bytes that each port asks the operating system to hold for datagrams that have arrived and not been read yet. Zero leaves the system's default.<para />
        /// Datagrams that find no room are lost, and the default (208 KB on Linux, 64 KB on Windows) holds about a hundred of them:
        /// less than what a thousand clients send while the process stands still for a garbage collection.
        /// Linux gives at most net.core.rmem_max, without saying so.
        /// </summary>
        public int ReceiveBufferSize { get; set; } = 4 * 1024 * 1024;

        /// <summary>
        /// Seconds between two rounds in which every connection sends what is waiting and does what is due
        /// </summary>
        public double UpdateInterval { get; set; } = 0.005;

        /// <summary>
        /// The timings and limits of every connection. The rounds already put messages together, so nothing waits a second time.
        /// </summary>
        public ServerConnectionOptions Connection { get; set; } = new ServerConnectionOptions { MinSendInterval = 0 };
    }
}
