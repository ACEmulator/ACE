using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.Networking.Client.Protocol;
using ACE.Networking.Common;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Client
{
    /// <summary>
    /// A client's connection to a server: one UDP socket that logs in, and then sends and receives whole messages.
    /// On the wire it behaves as the retail client does (<see cref="ClientProtocol"/>).<para />
    /// Thread-safe. Each connection has one socket, one pending receive and one timer, and no thread of its own:
    /// it wakes only when a packet arrives or something is due, so one process can hold a thousand of them.
    /// </summary>
    public sealed class ClientConnection : IClientProtocolHost, IMessageSender, IAsyncDisposable
    {
        /// <summary>
        /// A server's packets are at most 484 bytes. This leaves room to see that a longer one is longer, and to drop it.
        /// </summary>
        private const int ReceiveBufferSize = 1024;

        private readonly ClientConnectionOptions options;
        private readonly TimeProvider timeProvider;
        private readonly ILogger logger;
        private readonly ClientProtocol protocol;

        // One generator for each direction, because the two are used on different threads
        private readonly Random sendLoss = new Random();
        private readonly Random receiveLoss = new Random();
        private long simulatedLosses;

        /// <summary>
        /// Guards <see cref="protocol"/> and the timer
        /// </summary>
        private readonly Lock gate = new Lock();

        private readonly Channel<InboundMessage> messages = Channel.CreateUnbounded<InboundMessage>(new UnboundedChannelOptions { SingleWriter = true });

        /// <summary>
        /// True once connected, or false when the connection closed first
        /// </summary>
        private readonly TaskCompletionSource<bool> connected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource<ConnectionClosed> closed = new TaskCompletionSource<ConnectionClosed>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly CancellationTokenSource shutdown = new CancellationTokenSource();

        private Socket socket;
        private SocketAddress primaryAddress;
        private SocketAddress secondaryAddress;
        private ITimer timer;
        private Task receiveLoop = Task.CompletedTask;
        private long startTimestamp;

        private int started;
        private int shutDown;

        /// <summary>
        /// Set, under the lock, when the protocol closes.
        /// The socket and the timer are released after the lock is, by whoever made the call that closed it.
        /// </summary>
        private bool closePending;

        /// <param name="timeProvider">The clock and the timers, for tests. By default, the system's.</param>
        /// <param name="logger">Where to log. The messages don't name the account, so a process with many connections wants a logger for each.</param>
        public ClientConnection(ClientConnectionOptions options, TimeProvider timeProvider = null, ILogger logger = null)
        {
            ArgumentNullException.ThrowIfNull(options);

            if (string.IsNullOrEmpty(options.Host))
                throw new ArgumentException("A host is required.", nameof(options));

            if (options.Port < 1 || options.Port >= IPEndPoint.MaxPort)
                throw new ArgumentOutOfRangeException(nameof(options), "The port, and the port after it, must be valid.");

            if (!(options.SimulatedPacketLoss >= 0 && options.SimulatedPacketLoss <= 1))
                throw new ArgumentOutOfRangeException(nameof(options), "The simulated packet loss must be from 0 to 1.");

            this.options = options;
            this.timeProvider = timeProvider ?? TimeProvider.System;
            this.logger = logger ?? LogManager.GetLogger(typeof(ClientConnection));

            protocol = new ClientProtocol(this, options.Account, options.Password, options.ClientVersion);
        }

        public ClientConnectionState State { get; private set; }

        /// <summary>
        /// Whole messages from the server, in the order in which they became whole. It ends when the connection closes.<para />
        /// Nothing limits how many can wait here, so keep reading.
        /// None come here when the options have a <see cref="ClientConnectionOptions.MessageHandler"/>.
        /// </summary>
        public ChannelReader<InboundMessage> Messages => messages.Reader;

        /// <summary>
        /// Completes when the connection closes, with the reason.
        /// </summary>
        public Task<ConnectionClosed> Completion => closed.Task;

        /// <summary>
        /// The server's clock, in seconds: the time of its last TimeSync, counted on from there. Null until the first one arrives.<para />
        /// retail: Timer::cur_time, which GameTime::UseTime reads for the time of day
        /// </summary>
        public double? ServerTime
        {
            get
            {
                lock (gate)
                    return protocol.GetServerTime(Now);
            }
        }

        public ClientConnectionStatistics GetStatistics()
        {
            lock (gate)
            {
                return new ClientConnectionStatistics(
                    protocol.DatagramsSent,
                    protocol.DatagramsReceived,
                    protocol.DatagramsDropped,
                    protocol.ChecksumFailures,
                    Interlocked.Read(ref simulatedLosses),
                    protocol.PacketsResent,
                    protocol.UnacknowledgedPackets,
                    protocol.PartialMessages,
                    protocol.RoundTripTime);
            }
        }

        /// <summary>
        /// Logs in, and returns once the server has accepted the connection.
        /// Whether the account and password were right arrives afterwards, as a message.
        /// </summary>
        /// <exception cref="ClientConnectionException">The server didn't answer, or closed the connection.</exception>
        /// <exception cref="SocketException">The host couldn't be resolved, or the socket couldn't be opened.</exception>
        public async Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref started, 1) != 0)
                throw new InvalidOperationException("The connection has already been started.");

            var address = await ResolveAsync(options.Host, cancellationToken).ConfigureAwait(false);

            socket = new Socket(address.AddressFamily, SocketType.Dgram, ProtocolType.Udp);

            var anyAddress = address.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any;

            socket.Bind(new IPEndPoint(options.LocalAddress ?? anyAddress, options.LocalPort));

            // Without this, Windows turns an ICMP "port unreachable" into an error on the next receive
            if (OperatingSystem.IsWindows())
                socket.IOControl(unchecked((int)0x9800000C), new byte[] { 0 }, null);

            primaryAddress = new IPEndPoint(address, options.Port).Serialize();
            secondaryAddress = new IPEndPoint(address, options.Port + 1).Serialize();

            startTimestamp = timeProvider.GetTimestamp();
            timer = timeProvider.CreateTimer(OnTimer, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

            lock (gate)
            {
                protocol.Start(Now, (uint)timeProvider.GetUtcNow().ToUnixTimeSeconds());

                ScheduleTimer();
            }

            receiveLoop = ReceiveLoopAsync(shutdown.Token);

            bool established;

            try
            {
                established = await connected.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                LogOff();

                throw;
            }

            if (!established)
                throw new ClientConnectionException(await closed.Task.ConfigureAwait(false));
        }

        /// <summary>
        /// Sends a message. A long one is split into fragments.
        /// </summary>
        /// <exception cref="InvalidOperationException">The connection isn't established.</exception>
        public void Send(GameMessageGroup queue, ReadOnlySpan<byte> message)
        {
            Queue(queue, message);
            Flush();
        }

        /// <summary>
        /// Queues a message without sending it yet.<para />
        /// The messages queued before a <see cref="Flush"/> go out together, as those that the retail client queues within one frame do.
        /// They share packets, and leave in the retail client's order, which isn't the order in which they were queued.
        /// </summary>
        /// <exception cref="InvalidOperationException">The connection isn't established.</exception>
        public void Queue(GameMessageGroup queue, ReadOnlySpan<byte> message)
        {
            lock (gate)
            {
                if (protocol.State != ClientConnectionState.Connected)
                    throw new InvalidOperationException("The connection isn't established.");

                protocol.Send(queue, message);
            }
        }

        /// <summary>
        /// Sends what has been queued.
        /// </summary>
        public void Flush()
        {
            bool close;

            lock (gate)
            {
                if (protocol.State != ClientConnectionState.Connected)
                    return;

                protocol.Update(Now);

                close = AfterProtocolCall();
            }

            if (close)
                ShutDown();
        }

        /// <summary>
        /// Tells the server that this client is leaving, and closes the connection.
        /// </summary>
        public void LogOff()
        {
            lock (gate)
                protocol.LogOff();

            ShutDown();
        }

        public async ValueTask DisposeAsync()
        {
            LogOff();

            await receiveLoop.ConfigureAwait(false);

            shutdown.Dispose();
        }

        void IClientProtocolHost.SendDatagram(ReadOnlySpan<byte> datagram, ServerPort port)
        {
            if (IsLostForTesting(sendLoss))
                return;

            try
            {
                var address = port == ServerPort.Primary ? primaryAddress : secondaryAddress;

                if (PacketLog.IsEnabled)
                    PacketLog.Sent(datagram, socket.LocalEndPoint, address);

                socket.SendTo(datagram, SocketFlags.None, address);
            }
            catch (SocketException exception)
            {
                // A datagram that can't be sent is a lost datagram, which the protocol recovers from
                if (logger.IsEnabled(LogLevel.Debug))
                    logger.LogDebug("Sending a datagram failed: {Error}", exception.SocketErrorCode);
            }
            catch (ObjectDisposedException)
            {
            }
        }

        void IClientProtocolHost.OnMessage(GameMessageGroup queue, ReadOnlySpan<byte> message)
        {
            var handler = options.MessageHandler;

            if (handler == null)
            {
                // The span is the protocol's own buffer, and the reader is on another thread
                messages.Writer.TryWrite(new InboundMessage(queue, message.ToArray()));

                return;
            }

            try
            {
                handler(queue, message);
            }
            catch (Exception exception)
            {
                // One message that the application fails on must not end the receive loop
                MessageHeader.TryReadOpcode(message, out var opcode);

                logger.LogError(exception, "A message was not handled: queue {Queue}, opcode {Opcode:X}, {Length} bytes", queue, (uint)opcode, message.Length);
            }
        }

        void IClientProtocolHost.OnStateChanged(ClientConnectionState state, ConnectionClosed closedWith)
        {
            State = state;

            if (state == ClientConnectionState.Closed)
                logger.LogInformation("Connection closed, {Reason}", closedWith.Reason);
            else
                logger.LogInformation("Connection state {State}", state);

            if (state == ClientConnectionState.Connected)
                connected.TrySetResult(true);

            if (state != ClientConnectionState.Closed)
                return;

            closePending = true;

            closed.TrySetResult(closedWith);
            connected.TrySetResult(false);
            messages.Writer.TryComplete();
        }

        private double Now => timeProvider.GetElapsedTime(startTimestamp).TotalSeconds;

        private static async Task<IPAddress> ResolveAsync(string host, CancellationToken cancellationToken)
        {
            if (IPAddress.TryParse(host, out var parsed))
                return parsed;

            var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);

            foreach (var address in addresses)
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                    return address;
            }

            if (addresses.Length == 0)
                throw new SocketException((int)SocketError.HostNotFound);

            return addresses[0];
        }

        private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
        {
            var buffer = GC.AllocateUninitializedArray<byte>(ReceiveBufferSize);
            var from = new SocketAddress(socket.AddressFamily);
            var local = socket.LocalEndPoint;

            while (!cancellationToken.IsCancellationRequested)
            {
                int length;

                try
                {
                    length = await socket.ReceiveFromAsync(buffer.AsMemory(), SocketFlags.None, from, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException exception) when (exception.SocketErrorCode == SocketError.ConnectionReset || exception.SocketErrorCode == SocketError.MessageSize)
                {
                    // Neither is about this socket: an ICMP error for something sent earlier, or a datagram too long to be a server's
                    continue;
                }
                catch (SocketException exception)
                {
                    logger.LogWarning("Receiving failed: {Error}", exception.SocketErrorCode);

                    break;
                }

                if (!IsSameEndPoint(from, primaryAddress) && !IsSameEndPoint(from, secondaryAddress))
                    continue;

                if (IsLostForTesting(receiveLoss))
                    continue;

                if (PacketLog.IsEnabled)
                    PacketLog.Received(buffer.AsSpan(0, length), from, local);

                bool close;

                lock (gate)
                {
                    protocol.OnDatagram(buffer.AsSpan(0, length), Now);

                    close = AfterProtocolCall();
                }

                if (close)
                    ShutDown();
            }

            // The loop ends with the connection still open only when the socket failed
            lock (gate)
                protocol.Abort(DisconnectReason.SocketError);

            ShutDown();
        }

        /// <summary>
        /// Compares port and IP address.
        /// Their offsets in a socket address are the same on every system, which the layout of the family before them is not.
        /// </summary>
        private static bool IsSameEndPoint(SocketAddress a, SocketAddress b)
        {
            if (a.Family != b.Family || a.Size != b.Size)
                return false;

            var first = a.Buffer.Span;
            var second = b.Buffer.Span;

            if (a.Family == AddressFamily.InterNetworkV6)
                return first.Slice(2, 2).SequenceEqual(second.Slice(2, 2)) && first.Slice(8, 16).SequenceEqual(second.Slice(8, 16));

            return first.Slice(2, 6).SequenceEqual(second.Slice(2, 6));
        }

        private bool IsLostForTesting(Random random)
        {
            if (options.SimulatedPacketLoss <= 0 || random.NextDouble() >= options.SimulatedPacketLoss)
                return false;

            Interlocked.Increment(ref simulatedLosses);

            return true;
        }

        private void OnTimer(object state)
        {
            bool close;

            lock (gate)
            {
                protocol.Update(Now);

                close = AfterProtocolCall();
            }

            if (close)
                ShutDown();
        }

        /// <summary>
        /// Call with the lock held, after anything that may have changed what the protocol needs next.
        /// Returns true when the caller must call <see cref="ShutDown"/> once it has released the lock.
        /// </summary>
        private bool AfterProtocolCall()
        {
            if (closePending)
                return true;

            ScheduleTimer();

            return false;
        }

        private void ScheduleTimer()
        {
            var next = protocol.GetNextUpdateTime();

            if (double.IsPositiveInfinity(next))
            {
                timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

                return;
            }

            // Timers can fire a little early, and some of the protocol's tests are "more than", so aim just past the mark
            var delay = Math.Max(0, next - Now) + 0.001;

            timer.Change(TimeSpan.FromSeconds(delay), Timeout.InfiniteTimeSpan);
        }

        private void ShutDown()
        {
            if (Interlocked.Exchange(ref shutDown, 1) != 0)
                return;

            shutdown.Cancel();
            timer?.Dispose();
            socket?.Dispose();

            // For a connection that was never started
            closed.TrySetResult(new ConnectionClosed(DisconnectReason.LoggedOff));
            connected.TrySetResult(false);
            messages.Writer.TryComplete();
        }
    }
}
