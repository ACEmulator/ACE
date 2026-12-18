using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Server
{
    /// <summary>
    /// A server's two UDP ports, and the connections of its clients.<para />
    /// Each port has a thread that receives, blocked in the socket, and hands every packet to its connection at once.
    /// A third thread goes round the connections, so that each sends what is waiting and does what is due.
    /// None of this runs on the application's threads, which only queue messages (<see cref="ServerConnection.Send"/>).<para />
    /// A client logs in on the first port. From its answer to the connect request on, which it sends to the second port,
    /// the server sends to where that answer came from, and from the second port: that is the way that the client's router keeps open.
    /// </summary>
    public sealed class NetworkServer : IDisposable
    {
        private static readonly ILogger log = LogManager.GetLogger(typeof(NetworkServer));

        /// <summary>
        /// One client: where it is, and its connection
        /// </summary>
        private sealed class Peer : IServerConnectionTransport
        {
            private readonly NetworkServer server;

            /// <summary>
            /// Where the login request came from, and where the client's packets have to come from
            /// </summary>
            public readonly SocketAddress Address;

            /// <summary>
            /// Where the answer to the connect request came from. Null until then.
            /// </summary>
            public volatile SocketAddress SecondaryAddress;

            public ServerConnection Connection;

            public Peer(NetworkServer server, SocketAddress address)
            {
                this.server = server;

                Address = address;
            }

            public void SendDatagram(ReadOnlySpan<byte> datagram)
            {
                var secondaryAddress = SecondaryAddress;

                if (secondaryAddress == null)
                    server.SendTo(server.primary, datagram, Address);
                else
                    server.SendTo(server.secondary, datagram, secondaryAddress);
            }
        }

        private sealed class Listener
        {
            public Socket Socket;
            public Thread Thread;

            // Written by the listener's thread only
            public long Received;
            public long Dropped;
        }

        private readonly NetworkServerOptions options;
        private readonly Func<IPEndPoint, IServerConnectionHost> connectionRequested;
        private readonly IServerConnectionHost refusalHost;

        /// <summary>
        /// A client's id is its index here. Only the first port's thread adds, and anybody may take away, with <see cref="Release"/>.
        /// </summary>
        private readonly Peer[] peers;

        private readonly long startTimestamp = Stopwatch.GetTimestamp();
        private readonly ManualResetEventSlim stopSignal = new ManualResetEventSlim(false, spinCount: 0);

        private readonly Listener primary = new Listener();
        private readonly Listener secondary = new Listener();

        private Thread updateThread;

        private int connectionCount;
        private long connectionsRefused;
        private long sendErrors;

        private bool started;
        private volatile bool stopping;

        /// <param name="connectionRequested">
        /// Called when a login request arrives from an address that has no connection, on the first port's thread.
        /// It returns the host of the new connection, which hears of the login request next, or null to give the address no connection.
        /// </param>
        /// <param name="refusalHost">
        /// The host for the login requests that get no connection, because there is no room or because <paramref name="connectionRequested"/> returned null.
        /// Such a request goes to a connection that is not kept, and that ends when the host's OnLoginRequest returns:
        /// in it the host accepts the login, sends the message that says why, and closes.
        /// Without this host, those requests are left unanswered.
        /// </param>
        public NetworkServer(NetworkServerOptions options, Func<IPEndPoint, IServerConnectionHost> connectionRequested, IServerConnectionHost refusalHost = null)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(connectionRequested);

            if (options.Port < 1 || options.Port >= IPEndPoint.MaxPort)
                throw new ArgumentOutOfRangeException(nameof(options), "The port, and the port after it, must be valid.");

            if (options.MaxConnections < 1 || options.MaxConnections > ushort.MaxValue + 1)
                throw new ArgumentOutOfRangeException(nameof(options), "The most connections must be from 1 to 65,536.");

            if (!(options.UpdateInterval > 0))
                throw new ArgumentOutOfRangeException(nameof(options), "The update interval must be more than zero.");

            this.options = options;
            this.connectionRequested = connectionRequested;
            this.refusalHost = refusalHost;

            peers = new Peer[options.MaxConnections];
        }

        /// <summary>
        /// The clients that have a connection, logged in or on their way
        /// </summary>
        public int ConnectionCount => Volatile.Read(ref connectionCount);

        public long DatagramsReceived => Volatile.Read(ref primary.Received) + Volatile.Read(ref secondary.Received);

        /// <summary>
        /// Datagrams that were malformed, or that belonged to no connection
        /// </summary>
        public long DatagramsDropped => Volatile.Read(ref primary.Dropped) + Volatile.Read(ref secondary.Dropped);

        /// <summary>
        /// Login requests that got no connection, because there was no room or because the application wanted none, answered or not
        /// </summary>
        public long ConnectionsRefused => Volatile.Read(ref connectionsRefused);

        /// <summary>
        /// Datagrams that the socket refused to send
        /// </summary>
        public long SendErrors => Volatile.Read(ref sendErrors);

        /// <summary>
        /// Seconds since this server was made: the clock of its connections
        /// </summary>
        private double Now => Stopwatch.GetElapsedTime(startTimestamp).TotalSeconds;

        /// <summary>
        /// Opens the two ports, and starts the threads.
        /// </summary>
        /// <exception cref="SocketException">A port is in use, or the address is not this machine's.</exception>
        public void Start()
        {
            if (started)
                throw new InvalidOperationException("The server has been started already.");

            var first = Bind(options.Port);

            try
            {
                secondary.Socket = Bind(options.Port + 1);
            }
            catch
            {
                first.Dispose();

                throw;
            }

            primary.Socket = first;
            started = true;

            primary.Thread = StartThread(() => Receive(primary), $"Network receive {options.Port}");
            secondary.Thread = StartThread(() => Receive(secondary), $"Network receive {options.Port + 1}");
            updateThread = StartThread(UpdateConnections, "Network update");

            log.LogInformation("Listening on {Address}, ports {Port} and {SecondPort}, with a receive buffer of {ReceiveBufferSize:N0} bytes", options.Address, options.Port, options.Port + 1, first.ReceiveBufferSize);
        }

        /// <summary>
        /// Ends the threads and closes the ports. The connections are left as they are: to tell the clients, close them first.
        /// </summary>
        public void Stop()
        {
            if (!started || stopping)
                return;

            stopping = true;
            stopSignal.Set();

            Join(updateThread);

            // Closing a socket ends the receive that its thread is blocked in
            primary.Socket.Close();
            secondary.Socket.Close();

            Join(primary.Thread);
            Join(secondary.Thread);

            log.LogInformation("Stopped listening on {Address}, ports {Port} and {SecondPort}", options.Address, options.Port, options.Port + 1);
        }

        public void Dispose()
        {
            Stop();
            stopSignal.Dispose();
        }

        private Socket Bind(int port)
        {
            var socket = new Socket(options.Address.AddressFamily, SocketType.Dgram, ProtocolType.Udp);

            try
            {
                if (options.ReceiveBufferSize > 0)
                    socket.ReceiveBufferSize = options.ReceiveBufferSize;

                socket.Bind(new IPEndPoint(options.Address, port));
            }
            catch
            {
                socket.Dispose();

                throw;
            }

            return socket;
        }

        private static Thread StartThread(ThreadStart run, string name)
        {
            var thread = new Thread(run) { Name = name, IsBackground = true };

            thread.Start();

            return thread;
        }

        private static void Join(Thread thread)
        {
            // A host can stop the server from inside one of its calls
            if (thread != Thread.CurrentThread)
                thread.Join();
        }

        private void Receive(Listener listener)
        {
            var buffer = new byte[WireFormat.MaxDatagramSize];
            var from = new SocketAddress(listener.Socket.AddressFamily);
            var local = listener.Socket.LocalEndPoint;

            while (!stopping)
            {
                int length;

                try
                {
                    length = listener.Socket.ReceiveFrom(buffer, SocketFlags.None, from);
                }
                catch (Exception) when (stopping)
                {
                    return;
                }
                catch (SocketException exception) when (exception.SocketErrorCode == SocketError.MessageSize || exception.SocketErrorCode == SocketError.ConnectionReset || exception.SocketErrorCode == SocketError.NetworkReset)
                {
                    // A datagram longer than any packet, or Windows telling that an earlier datagram of ours reached nobody
                    listener.Dropped++;

                    continue;
                }
                catch (Exception exception)
                {
                    log.LogCritical(exception, "Receiving on {EndPoint} failed, and has ended", listener.Socket.LocalEndPoint);

                    return;
                }

                listener.Received++;

                if (PacketLog.IsEnabled)
                    PacketLog.Received(buffer.AsSpan(0, length), from, local);

                if (!InboundPacket.TryParse(buffer.AsSpan(0, length), out var packet))
                {
                    listener.Dropped++;

                    continue;
                }

                try
                {
                    var taken = listener == primary ? RouteFirstPort(packet, from) : RouteSecondPort(packet, from);

                    if (!taken)
                        listener.Dropped++;
                }
                catch (Exception exception)
                {
                    // One packet that a host fails on must not end the thread
                    log.LogError(exception, "A packet from {EndPoint} was not handled", ToEndPoint(from));
                }
            }
        }

        private bool RouteFirstPort(in InboundPacket packet, SocketAddress from)
        {
            Peer peer;

            if (packet.Has(PacketHeaderFlags.LoginRequest))
            {
                peer = FindOrAddPeer(from);

                if (peer == null)
                    Refuse(packet, from);
            }
            else
            {
                peer = packet.Id < peers.Length ? Volatile.Read(ref peers[packet.Id]) : null;

                // The id is no secret, so the packet has to come from where the client logged in
                if (peer != null && !SameEndPoint(peer.Address, from))
                    peer = null;
            }

            if (peer == null)
                return false;

            peer.Connection.OnPacket(packet, Now);

            return true;
        }

        private bool RouteSecondPort(in InboundPacket packet, SocketAddress from)
        {
            // The retail client also sends a command here every 110 seconds, which nothing answers
            if (!packet.Has(PacketHeaderFlags.ConnectResponse))
                return packet.Has(PacketHeaderFlags.CICMDCommand);

            var cookie = packet.ConnectResponse;

            for (var i = 0; i < peers.Length; i++)
            {
                var peer = Volatile.Read(ref peers[i]);

                if (peer == null)
                    continue;

                var connection = peer.Connection;

                // The client's router can give this way another port, but not another address
                if (connection.Cookie != cookie || connection.State != ServerConnectionState.AwaitingConnectResponse || !SameAddress(peer.Address, from))
                    continue;

                peer.SecondaryAddress = Copy(from);

                connection.OnPacket(packet, Now);

                return true;
            }

            return false;
        }

        private Peer FindOrAddPeer(SocketAddress from)
        {
            var free = -1;

            for (var i = 0; i < peers.Length; i++)
            {
                var peer = Volatile.Read(ref peers[i]);

                if (peer != null && SameEndPoint(peer.Address, from))
                {
                    if (peer.Connection.State != ServerConnectionState.Closed)
                        return peer;

                    // The client starts again before its closed connection was cleared away
                    Release(i, peer);

                    peer = null;
                }

                if (peer == null && free < 0)
                    free = i;
            }

            IServerConnectionHost host = null;

            if (free >= 0)
                host = connectionRequested(ToEndPoint(from));

            if (host == null)
                return null;

            var added = NewPeer(from, host, (ushort)free);

            Volatile.Write(ref peers[free], added);
            Interlocked.Increment(ref connectionCount);

            return added;
        }

        private Peer NewPeer(SocketAddress from, IServerConnectionHost host, ushort clientId)
        {
            // The cookie and the seeds are all that tells the client's packets from anybody else's
            Span<byte> random = stackalloc byte[16];

            RandomNumberGenerator.Fill(random);

            var cookie = BinaryPrimitives.ReadUInt64LittleEndian(random);
            var serverSeed = BinaryPrimitives.ReadUInt32LittleEndian(random.Slice(8));
            var clientSeed = BinaryPrimitives.ReadUInt32LittleEndian(random.Slice(12));

            var peer = new Peer(this, Copy(from));

            peer.Connection = new ServerConnection(peer, host, options.Connection, options.ServerId, clientId, cookie, serverSeed, clientSeed);

            return peer;
        }

        /// <summary>
        /// A login request gets no connection. With a host for that, it is answered by a connection that is in nobody's way: it has no place among the others, and it ends here.
        /// </summary>
        private void Refuse(in InboundPacket packet, SocketAddress from)
        {
            Interlocked.Increment(ref connectionsRefused);

            if (refusalHost == null)
                return;

            // The id after the last place (0 when there are 65,536 of them): what the client sends back finds no connection, by its id, its cookie or its address
            var connection = NewPeer(from, refusalHost, (ushort)peers.Length).Connection;

            connection.OnPacket(packet, Now);
            connection.Close();
        }

        private void Release(int index, Peer peer)
        {
            if (Interlocked.CompareExchange(ref peers[index], null, peer) == peer)
                Interlocked.Decrement(ref connectionCount);
        }

        private void UpdateConnections()
        {
            var next = Now;

            while (!stopping)
            {
                var now = Now;

                for (var i = 0; i < peers.Length; i++)
                {
                    var peer = Volatile.Read(ref peers[i]);

                    if (peer == null)
                        continue;

                    try
                    {
                        peer.Connection.Update(now);
                    }
                    catch (Exception exception)
                    {
                        log.LogError(exception, "The connection of {EndPoint} was not updated", ToEndPoint(peer.Address));
                    }

                    if (peer.Connection.State == ServerConnectionState.Closed)
                        Release(i, peer);
                }

                // A round that took longer than the interval is not made up for
                next = Math.Max(next + options.UpdateInterval, Now);

                var wait = next - Now;

                if (wait > 0)
                    stopSignal.Wait(TimeSpan.FromSeconds(wait));
            }
        }

        private void SendTo(Listener listener, ReadOnlySpan<byte> datagram, SocketAddress address)
        {
            try
            {
                if (PacketLog.IsEnabled)
                    PacketLog.Sent(datagram, listener.Socket.LocalEndPoint, address);

                listener.Socket.SendTo(datagram, SocketFlags.None, address);
            }
            catch (SocketException exception)
            {
                // A datagram that is not sent is a datagram that was lost: the client asks for it again
                Interlocked.Increment(ref sendErrors);

                if (log.IsEnabled(LogLevel.Debug))
                    log.LogDebug("Sending to {EndPoint} failed: {Error}", ToEndPoint(address), exception.SocketErrorCode);
            }
            catch (ObjectDisposedException)
            {
                // The server has been stopped
            }
        }

        private static SocketAddress Copy(SocketAddress address)
        {
            var copy = new SocketAddress(address.Family, address.Size);

            address.Buffer.Span.Slice(0, address.Size).CopyTo(copy.Buffer.Span);

            return copy;
        }

        private static bool SameEndPoint(SocketAddress a, SocketAddress b)
        {
            return a.Size == b.Size && a.Buffer.Span.Slice(0, a.Size).SequenceEqual(b.Buffer.Span.Slice(0, b.Size));
        }

        /// <summary>
        /// True when two socket addresses differ in nothing but the port, which is in bytes 2 and 3 for IPv4 and IPv6, on every system.
        /// </summary>
        private static bool SameAddress(SocketAddress a, SocketAddress b)
        {
            if (a.Size != b.Size)
                return false;

            var first = a.Buffer.Span.Slice(0, a.Size);
            var second = b.Buffer.Span.Slice(0, b.Size);

            return first.Slice(0, 2).SequenceEqual(second.Slice(0, 2)) && first.Slice(4).SequenceEqual(second.Slice(4));
        }

        private IPEndPoint ToEndPoint(SocketAddress address)
        {
            return (IPEndPoint)new IPEndPoint(options.Address, 0).Create(address);
        }
    }
}
