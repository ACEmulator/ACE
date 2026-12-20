using System.Net;

using ACE.Networking.Client.Protocol;

namespace ACE.Networking.Client
{
    /// <summary>
    /// What a <see cref="ClientConnection"/> needs to log in to a server, and where the server's messages go
    /// </summary>
    public sealed class ClientConnectionOptions
    {
        /// <summary>
        /// The server's host name or IP address
        /// </summary>
        public required string Host { get; init; }

        /// <summary>
        /// The first of the server's two ports. The second is the one after it.
        /// </summary>
        public int Port { get; init; } = 9000;

        public required string Account { get; init; }

        public required string Password { get; init; }

        /// <summary>
        /// The client's version, which the login request carries: the last retail client's by default.
        /// A server for another version of the game asks for its own.
        /// </summary>
        public string ClientVersion { get; init; } = ClientProtocol.RetailClientVersion;

        /// <summary>
        /// The local UDP port to use, or 0 to let the system choose
        /// </summary>
        public int LocalPort { get; init; }

        /// <summary>
        /// The local address to use, or null for any
        /// </summary>
        public IPAddress LocalAddress { get; init; }

        /// <summary>
        /// For testing: the share of datagrams, in each direction, to throw away as if the network had lost them. From 0, the default, to 1.
        /// </summary>
        public double SimulatedPacketLoss { get; init; }

        /// <summary>
        /// When set, each whole message from the server goes to this handler, and none to <see cref="ClientConnection.Messages"/>.
        /// That saves the copy of each message, and the hop to the thread that reads the channel.<para />
        /// An exception that the handler throws is logged, and the connection goes on with the next message.
        /// </summary>
        public ClientMessageHandler MessageHandler { get; init; }
    }
}
