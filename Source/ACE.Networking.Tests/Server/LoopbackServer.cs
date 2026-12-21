using System;
using System.Net;
using System.Net.Sockets;

using ACE.Networking.Server;

namespace ACE.Networking.Tests.Server
{
    internal static class LoopbackServer
    {
        /// <summary>
        /// Starts a server on two free ports of this machine, for the application's one host.
        /// </summary>
        public static NetworkServer Start(EchoApp app, out int port, Action<NetworkServerOptions> configure = null, IServerConnectionHost refusalHost = null)
        {
            for (var attempt = 0; ; attempt++)
            {
                port = 20000 + 2 * Random.Shared.Next(0, 10000);

                var options = new NetworkServerOptions { Address = IPAddress.Loopback, Port = port };

                configure?.Invoke(options);

                var server = new NetworkServer(options, endPoint => app.RefuseConnections ? null : app, refusalHost);

                try
                {
                    server.Start();

                    return server;
                }
                catch (SocketException) when (attempt < 20)
                {
                    server.Dispose();
                }
            }
        }
    }
}
