using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.Server.Network.Managers;

namespace ACE.Server.Network
{
    // Each listener receives on a thread of its own, blocked in ReceiveFrom.
    // An asynchronous receive (BeginReceiveFrom, ReceiveFromAsync) costs more CPU for each packet received,
    // and on Linux it also makes every SendTo on the same socket several times more expensive while it is pending.
    public class ConnectionListener
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static readonly ILogger packetLog = LogManager.GetLogger("Packets");

        public Socket Socket { get; private set; }

        public IPEndPoint ListenerEndpoint { get; private set; }

        private readonly uint listeningPort;

        private readonly byte[] buffer = new byte[ClientPacket.MaxPacketSize];

        private readonly IPAddress listeningHost;

        private volatile bool isShutdown;

        public ConnectionListener(IPAddress host, uint port)
        {
            log.LogDebug("ConnectionListener ctor, host {Host} port {Port}", host, port);

            listeningHost = host;
            listeningPort = port;
        }

        public void Start()
        {
            log.LogDebug("Starting ConnectionListener, host {ListeningHost} port {ListeningPort}", listeningHost, listeningPort);

            try
            {
                ListenerEndpoint = new IPEndPoint(listeningHost, (int)listeningPort);
                Socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                Socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                //if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                //{
                //    var sioUdpConnectionReset = -1744830452;
                //    var inValue = new byte[] { 0 };
                //    var outValue = new byte[] { 0 };
                //    Socket.IOControl(sioUdpConnectionReset, inValue, outValue);
                //}

                Socket.Bind(ListenerEndpoint);

                var thread = new Thread(Listen);
                thread.Name = $"Connection Listener {listeningPort}";
                thread.IsBackground = true;
                thread.Start();
            }
            catch (Exception exception)
            {
                log.LogCritical("Network Socket has thrown: {Message}", exception.Message);
            }
        }

        public void Shutdown()
        {
            log.LogDebug("Shutting down ConnectionListener, host {ListeningHost} port {ListeningPort}", listeningHost, listeningPort);

            isShutdown = true;

            // Closing the socket ends the ReceiveFrom that the listener's thread is blocked in
            if (Socket != null && Socket.IsBound)
                Socket.Close();
        }

        private void Listen()
        {
            var clientAddress = new SocketAddress(Socket.AddressFamily);

            while (!isShutdown)
            {
                try
                {
                    int dataSize = Socket.ReceiveFrom(buffer, SocketFlags.None, clientAddress);

                    OnDataReceive(dataSize, (IPEndPoint)ListenerEndpoint.Create(clientAddress));
                }
                catch (Exception) when (isShutdown)
                {
                    // Shutdown() closed the socket
                }
                catch (SocketException socketException)
                {
                    // If we get "Connection has been forcibly closed..." error, just eat the exception and continue on
                    // This gets sent when the remote host terminates the connection (on UDP? interesting...)
                    // TODO: There might be more, should keep an eye out. Logged message will help here.
                    if (socketException.SocketErrorCode == SocketError.MessageSize ||
                        socketException.SocketErrorCode == SocketError.NetworkReset ||
                        socketException.SocketErrorCode == SocketError.ConnectionReset)
                    {
                        log.LogDebug("ConnectionListener({ListeningHost}, {ListeningPort}).Listen() has thrown {SocketErrorCode}: {Message}", listeningHost, listeningPort, socketException.SocketErrorCode, socketException.Message);
                    }
                    else
                    {
                        log.LogCritical("ConnectionListener({ListeningHost}, {ListeningPort}).Listen() has thrown {SocketErrorCode}: {Message}", listeningHost, listeningPort, socketException.SocketErrorCode, socketException.Message);
                        return;
                    }
                }
                catch (Exception exception)
                {
                    log.LogCritical("ConnectionListener({ListeningHost}, {ListeningPort}).Listen() has thrown: {Message}", listeningHost, listeningPort, exception.Message);
                    return;
                }
            }
        }

        private void OnDataReceive(int dataSize, IPEndPoint ipEndpoint)
        {
            // TO-DO: generate ban entries here based on packet rates of endPoint, IP Address, and IP Address Range

            if (packetLog.IsEnabled(LogLevel.Debug))
            {
                byte[] data = new byte[dataSize];
                Buffer.BlockCopy(buffer, 0, data, 0, dataSize);

                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"Received Packet (Len: {data.Length}) [{ipEndpoint.Address}:{ipEndpoint.Port}=>{ListenerEndpoint.Address}:{ListenerEndpoint.Port}]");
                sb.AppendLine(data.BuildPacketString());
                packetLog.LogDebug("{Sb}", sb);
            }

            var packet = new ClientPacket();

            if (packet.Unpack(buffer, dataSize))
            {
                try
                {
                    NetworkManager.ProcessPacket(this, packet, ipEndpoint);
                }
                catch (Exception ex)
                {
                    // One packet that fails must not end the listener.
                    // Left to propagate, the exception is caught in Listen() and nothing is received on this port again.
                    log.LogError(ex, "ConnectionListener({ListeningHost}, {ListeningPort}) failed to process a packet from client {ClientEndPoint}", listeningHost, listeningPort, ipEndpoint);
                }
            }

            packet.ReleaseBuffer();
        }
    }
}
