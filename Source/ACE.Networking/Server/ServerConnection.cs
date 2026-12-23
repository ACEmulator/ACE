using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

using ACE.Common.Cryptography;
using ACE.Networking.Common;
using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Server
{
    /// <summary>
    /// The server's side of one client's connection, with no socket and no clock of its own.
    /// It covers the handshake, checksum keys, acknowledgements, retransmission, and the way of messages into fragments and back.<para />
    /// The owner passes in the client's packets and the time, in seconds on any clock that only moves forward.
    /// Datagrams to send go to <see cref="IServerConnectionTransport"/>, and whole messages to <see cref="IServerConnectionHost"/>.<para />
    /// Every call can come from any thread. <see cref="Send"/> never waits for the others, which take their turns.
    /// </summary>
    public sealed class ServerConnection : IMessageSender
    {
        /// <summary>
        /// The id of every message's fragments: the mark of an ephemeral message, with no ordering stamp.<para />
        /// Deliberately not a retail server's id (those begin with 0x03 or 0x83): it says that this server is not a retail one.
        /// </summary>
        private const uint MessageId = 0x80000000;

        /// <summary>
        /// A request for this many packets leaves room for an acknowledgement beside it
        /// </summary>
        private const int MaxRetransmitRequestIds = WireFormat.MaxSequenceListCount - 1;

        [ThreadStatic]
        private static byte[] sendBuffer;

        private readonly IServerConnectionTransport transport;
        private readonly IServerConnectionHost host;
        private readonly ServerConnectionOptions options;
        private readonly ushort serverId;
        private readonly uint serverSeed;
        private readonly uint clientSeed;

        private readonly ISAAC outboundKeys;
        private readonly InboundSequenceTracker inbound;
        private readonly FragmentAssembler assembler;
        private readonly InboundMessageOrderer orderer;
        private readonly SentPacketStore sent;

        // One call at a time, but for Send, which takes only the second lock. The first is never taken inside the second.
        private readonly Lock stateLock = new Lock();
        private readonly Lock outboundLock = new Lock();

        private volatile ServerConnectionState state;

        // Send adds to the one, under the lock. Flush swaps the two under the lock, and then reads the other without it.
        private OutboundMessageQueue waiting;
        private OutboundMessageQueue sending;
        private bool sendingStopped;

        private readonly List<uint> pendingRejects = new List<uint>();

        private bool loginRequestReceived;
        private byte[] connectRequestDatagram;

        /// <summary>
        /// retail: FlowQueue::FlowQueue starts it at 1, so the first packet with a sequence of its own is number 2
        /// </summary>
        private uint highestSequenceSent = 1;

        private uint nextMessageSequence;

        /// <summary>
        /// When the last acknowledgement or request for retransmission became due
        /// </summary>
        private double lastAckTime;

        private double nextTimeSyncTime;
        private double nextSendTime;

        /// <summary>
        /// The time of the last call that came with one
        /// </summary>
        private double lastTime;

        /// <summary>
        /// What the timeouts count from: the last packet with a valid checksum, and until there is one, the first packet of any kind.
        /// A connection whose packets all fail their checksum has to end too, or it would keep its place for good.
        /// </summary>
        private double lastHeardTime = double.NaN;

        private bool pendingAck;
        private uint pendingAckSequence;
        private bool pendingRetransmitRequest;
        private bool pendingTimeSync;
        private bool pendingEchoResponse;
        private float echoClientTime;
        private double echoReceivedTime;

        /// <param name="serverId">The id in the header of the server's packets</param>
        /// <param name="clientId">The id that the client is told to put in the header of its packets</param>
        /// <param name="cookie">A number that nobody can guess. The client has to send it back to finish the handshake.</param>
        /// <param name="serverSeed">The seed of the checksum keys of the server's packets, which nobody can guess either</param>
        /// <param name="clientSeed">The seed of the checksum keys of the client's packets, likewise</param>
        public ServerConnection(IServerConnectionTransport transport, IServerConnectionHost host, ServerConnectionOptions options, ushort serverId, ushort clientId, ulong cookie, uint serverSeed, uint clientSeed)
        {
            ArgumentNullException.ThrowIfNull(transport);
            ArgumentNullException.ThrowIfNull(host);
            ArgumentNullException.ThrowIfNull(options);

            this.transport = transport;
            this.host = host;
            this.options = options;
            this.serverId = serverId;
            this.serverSeed = serverSeed;
            this.clientSeed = clientSeed;

            ClientId = clientId;
            Cookie = cookie;

            outboundKeys = new ISAAC(BitConverter.GetBytes(serverSeed));
            inbound = new InboundSequenceTracker(clientSeed, options.MaxSequenceGap, options.MaxMissingPackets);
            assembler = new FragmentAssembler(options.MaxMessageFragments, options.MaxHeldFragments);
            orderer = new InboundMessageOrderer(options.MaxHeldMessageBytes, options.MaxHeldMessages);
            sent = new SentPacketStore(options.MaxSentBytes, options.RetainedSentBytes);

            waiting = new OutboundMessageQueue(options.RetainedSendQueueBytes);
            sending = new OutboundMessageQueue(options.RetainedSendQueueBytes);
        }

        public ServerConnectionState State
        {
            get => state;
            private set => state = value;
        }

        public ushort ClientId { get; }

        public ulong Cookie { get; }

        /// <summary>
        /// When the last packet with a valid checksum arrived: NaN before the first one. A login request on an open connection doesn't count.
        /// </summary>
        public double LastReceiveTime { get; private set; } = double.NaN;

        /// <summary>
        /// Packets that were dropped because their checksum was wrong, or could not be checked
        /// </summary>
        public long ChecksumFailures { get; private set; }

        /// <summary>
        /// Packets that were dropped because they had arrived before
        /// </summary>
        public long DuplicatePackets { get; private set; }

        public long PacketsSent { get; private set; }

        public long PacketsResent { get; private set; }

        /// <summary>
        /// The packets that the client has not acknowledged yet
        /// </summary>
        public int UnacknowledgedPackets => sent.Count;

        /// <summary>
        /// The size of the connection's buffers: the one for the packets that the client has not acknowledged, and the two for the messages waiting to be sent
        /// </summary>
        public int BufferBytes
        {
            get
            {
                lock (outboundLock)
                    return sent.Capacity + waiting.Capacity + sending.Capacity;
            }
        }

        /// <summary>
        /// Queues a copy of a message for the client. It goes out with the next <see cref="Update"/> once the connect request has been sent.<para />
        /// Messages leave in the order in which they were queued, whatever their queues, and those of one update share packets.
        /// </summary>
        /// <param name="queue">The client's queue that the message is for</param>
        public void Send(GameMessageGroup queue, ReadOnlySpan<byte> message)
        {
            if (queue <= GameMessageGroup.InvalidQueue || queue >= GameMessageGroup.QueueMax)
                throw new ArgumentOutOfRangeException(nameof(queue), queue, "The client drops a message for a queue that it doesn't have.");

            lock (outboundLock)
            {
                if (!sendingStopped)
                    waiting.Enqueue((ushort)queue, message);
            }
        }

        /// <summary>
        /// Takes one packet from the client.
        /// </summary>
        public void OnPacket(in InboundPacket packet, double now)
        {
            lock (stateLock)
                HandlePacket(packet, now);
        }

        private void HandlePacket(in InboundPacket packet, double now)
        {
            if (State == ServerConnectionState.Closed)
                return;

            lastTime = now;

            if (double.IsNaN(lastHeardTime))
                lastHeardTime = now;

            var encrypted = packet.Has(PacketHeaderFlags.EncryptedChecksum);

            if (encrypted)
            {
                // The client has the seed of its keys from the connect request. A packet out of reach can't be checked, so it can't be told from a forged one.
                if (State == ServerConnectionState.AwaitingLogin || inbound.IsOutOfReach(packet.Sequence, encrypted: true))
                {
                    ChecksumFailures++;

                    return;
                }

                if (!inbound.TryPeekKey(packet.Sequence, out var key))
                {
                    DuplicatePackets++;

                    return;
                }

                if (key != packet.ChecksumKey)
                {
                    ChecksumFailures++;

                    return;
                }
            }
            else if (!packet.IsPlainChecksumValid)
            {
                ChecksumFailures++;

                return;
            }

            // This is from a client that has started again at the same address and port. It must not keep the session that it left behind from timing out.
            if (State == ServerConnectionState.Connected && packet.Has(PacketHeaderFlags.LoginRequest))
                return;

            LastReceiveTime = now;
            lastHeardTime = now;

            if (packet.Has(PacketHeaderFlags.LoginRequest))
            {
                HandleLoginRequest(packet);

                return;
            }

            if (packet.Has(PacketHeaderFlags.ConnectResponse))
            {
                HandleConnectResponse(packet, now);

                return;
            }

            if (State == ServerConnectionState.AwaitingLogin)
                return;

            // A packet with a plain checksum carries the last sequence that the client used
            if (encrypted || packet.Sequence != 0)
                inbound.Accept(packet.Sequence, encrypted);

            if (packet.Has(PacketHeaderFlags.RequestRetransmit))
            {
                for (var i = 0; i < packet.RetransmitRequest.Count; i++)
                {
                    var sequence = packet.RetransmitRequest[i];

                    if (!Resend(sequence) && !pendingRejects.Contains(sequence))
                        pendingRejects.Add(sequence);
                }
            }

            if (packet.Has(PacketHeaderFlags.RejectRetransmit))
            {
                for (var i = 0; i < packet.RetransmitReject.Count; i++)
                    inbound.Forget(packet.RetransmitReject[i]);
            }

            if (packet.Has(PacketHeaderFlags.AckSequence))
                sent.Acknowledge(packet.AckSequence, now);

            if (packet.Has(PacketHeaderFlags.EchoRequest))
            {
                pendingEchoResponse = true;
                echoClientTime = packet.EchoRequestTime;
                echoReceivedTime = now;

                host.OnEchoRequest(this, packet.EchoRequestTime);

                if (State == ServerConnectionState.Closed)
                    return;
            }

            if (packet.Has(PacketHeaderFlags.Disconnect))
            {
                Close(ConnectionCloseReason.ClientDisconnected, now);

                return;
            }

            if (packet.Has(PacketHeaderFlags.NetErrorDisconnect))
            {
                Close(ConnectionCloseReason.ClientNetError, now);

                return;
            }

            // No key stands behind a plain checksum, so messages are taken only from the packets that have one. Retail clients send them in no other.
            if (!encrypted)
                return;

            foreach (var fragment in packet.GetFragments())
            {
                var result = assembler.Add(fragment, out var message);

                if (result == FragmentResult.Complete)
                    Deliver(fragment.Sequence, message, now);
                else if (result == FragmentResult.OverLimit)
                    Close(ConnectionCloseReason.TooMuchHeld, now);

                if (State == ServerConnectionState.Closed)
                    return;
            }
        }

        /// <summary>
        /// Answers the client's login request with the connect request, which tells it the seeds of the checksum keys.<para />
        /// To turn a login down, accept it, send the message that says why, and close.
        /// </summary>
        public void AcceptLogin()
        {
            lock (stateLock)
                SendConnectRequest();
        }

        private void SendConnectRequest()
        {
            // The connection can have closed in the meantime, when the login was checked on another thread
            if (State == ServerConnectionState.Closed)
                return;

            if (State != ServerConnectionState.AwaitingLogin)
                throw new InvalidOperationException("The login has been accepted already.");

            var connectRequest = new ConnectRequestHeader
            {
                ServerTime = host.ServerTime,
                Cookie = Cookie,
                NetId = ClientId,
                ServerSeed = serverSeed,
                ClientSeed = clientSeed
            };

            Span<byte> bytes = stackalloc byte[WireFormat.ConnectRequestSize];

            connectRequest.Write(bytes);

            // Kept, because the client asks again when this one gets lost
            connectRequestDatagram = new byte[WireFormat.HeaderSize + WireFormat.ConnectRequestSize];

            var writer = new PacketWriter(connectRequestDatagram);

            writer.WriteConnectRequest(bytes);
            writer.Finish(sequence: 0, serverId, HeaderTime, options.Iteration);

            State = ServerConnectionState.AwaitingConnectResponse;

            Transmit(connectRequestDatagram);
        }

        /// <summary>
        /// Does what is due: acknowledgements, requests for retransmission, the server's time, the messages that are waiting, and the timeouts.
        /// </summary>
        public void Update(double now)
        {
            lock (stateLock)
                DoUpdate(now);
        }

        private void DoUpdate(double now)
        {
            if (State == ServerConnectionState.Closed)
                return;

            lastTime = now;

            if (now - lastHeardTime > (State == ServerConnectionState.Connected ? options.ReceiveTimeout : options.HandshakeTimeout))
            {
                Close(ConnectionCloseReason.TimedOut, now);

                return;
            }

            if (State == ServerConnectionState.AwaitingLogin)
                return;

            if (State == ServerConnectionState.Connected)
            {
                // While packets are missing, they are asked for and nothing is acknowledged: the client forgets every packet below an acknowledged one.
                // retail: SharedNet::EnqueueNaks, SharedNet::EnqueuePak
                if (inbound.MissingCount > 0)
                {
                    if (now - lastAckTime >= options.RetransmitRequestInterval)
                    {
                        pendingRetransmitRequest = true;
                        lastAckTime = now;
                    }
                }
                else if (now - lastAckTime >= options.AckInterval)
                {
                    // A packet can go missing before this is sent, and an acknowledgement above it would make the client forget it.
                    // retail: SharedNet::EnqueuePak
                    pendingAck = true;
                    pendingAckSequence = inbound.Highest;
                    lastAckTime = now;
                }

                if (now >= nextTimeSyncTime)
                {
                    pendingTimeSync = true;
                    nextTimeSyncTime = now + options.TimeSyncInterval;
                }
            }

            sent.RemoveOlderThan(now - options.SentPacketRetention);

            if (now >= nextSendTime)
                Flush(now);
        }

        /// <summary>
        /// Sends the messages that are waiting, and ends the connection. The client is not told.
        /// </summary>
        public void Close()
        {
            lock (stateLock)
                Close(ConnectionCloseReason.ClosedByServer, lastTime);
        }

        private void Close(ConnectionCloseReason reason, double now)
        {
            if (State == ServerConnectionState.Closed)
                return;

            lock (outboundLock)
                sendingStopped = true;

            if (reason == ConnectionCloseReason.ClosedByServer && State != ServerConnectionState.AwaitingLogin)
                Flush(now);

            State = ServerConnectionState.Closed;

            assembler.Clear();
            orderer.Clear();
            sent.Clear();
            waiting.Clear();
            sending.Clear();
            pendingRejects.Clear();

            host.OnClosed(this, reason);
        }

        private void HandleLoginRequest(in InboundPacket packet)
        {
            // The client repeats its login request until it sees the connect request, so that one was lost or is late
            if (State == ServerConnectionState.AwaitingConnectResponse)
            {
                Transmit(connectRequestDatagram);

                return;
            }

            if (State != ServerConnectionState.AwaitingLogin || loginRequestReceived)
                return;

            if (!LoginRequestHeader.TryParse(packet.LoginRequest, out var loginRequest))
                return;

            loginRequestReceived = true;

            host.OnLoginRequest(this, loginRequest);
        }

        private void HandleConnectResponse(in InboundPacket packet, double now)
        {
            if (State != ServerConnectionState.AwaitingConnectResponse || packet.ConnectResponse != Cookie)
                return;

            State = ServerConnectionState.Connected;

            lastAckTime = now;
            nextTimeSyncTime = now;

            host.OnConnected(this);
        }

        private void Deliver(uint sequence, ReadOnlySpan<byte> message, double now)
        {
            var order = orderer.Offer(sequence, message);

            if (order == MessageOrder.OverLimit)
            {
                Close(ConnectionCloseReason.TooMuchHeld, now);

                return;
            }

            if (order != MessageOrder.Next)
                return;

            host.OnMessage(this, message);

            while (State != ServerConnectionState.Closed && orderer.TryTakeNext(out var next))
                host.OnMessage(this, next);
        }

        private bool Resend(uint sequence)
        {
            if (!sent.TryGet(sequence, out var kept, out _))
                return false;

            var datagram = SendBuffer.AsSpan(0, kept.Length);

            kept.CopyTo(datagram);
            PacketWriter.SetRetransmission(datagram);

            Transmit(datagram);

            PacketsResent++;

            return true;
        }

        /// <summary>
        /// Packs what is waiting into packets, and sends them.
        /// </summary>
        private void Flush(double now)
        {
            lock (outboundLock)
            {
                if (sending.Count == 0)
                {
                    (waiting, sending) = (sending, waiting);

                    // The one that was sent from is empty now. Each of the two has its turn at every other flush.
                    waiting.GiveUpSpareRoom(now);
                }
            }

            var writer = new PacketWriter(SendBuffer);

            // The requests and the refusals go in packets with a plain checksum, which are not kept: sent again later, they would ask for what has arrived since
            if (pendingRetransmitRequest)
            {
                pendingRetransmitRequest = false;

                Span<uint> missing = stackalloc uint[MaxRetransmitRequestIds];

                var count = inbound.CopyMissing(missing);

                if (count > 0)
                    writer.WriteRetransmitRequest(missing.Slice(0, count));
            }

            while (pendingRejects.Count > 0)
            {
                var count = Math.Min(pendingRejects.Count, (writer.Remaining - sizeof(uint)) / sizeof(uint));

                if (count <= 0 || (writer.Flags & PacketHeaderFlags.RejectRetransmit) != 0)
                {
                    SendUnsequenced(ref writer);

                    continue;
                }

                writer.WriteRetransmitReject(CollectionsMarshal.AsSpan(pendingRejects).Slice(0, count));
                pendingRejects.RemoveRange(0, count);
            }

            var sequenced = sending.Count > 0 || pendingTimeSync || pendingEchoResponse;

            if (!sequenced)
            {
                if (pendingAck)
                {
                    if (writer.Remaining < WireFormat.AckSequenceSize)
                        SendUnsequenced(ref writer);

                    writer.WriteAck(pendingAckSequence);
                    pendingAck = false;
                }

                if (writer.PayloadLength > 0)
                    SendUnsequenced(ref writer);

                return;
            }

            if (writer.PayloadLength > 0)
                SendUnsequenced(ref writer);

            if (pendingAck)
            {
                writer.WriteAck(pendingAckSequence);
                pendingAck = false;
            }

            if (pendingTimeSync)
            {
                writer.WriteTimeSync(host.ServerTime);
                pendingTimeSync = false;
            }

            if (pendingEchoResponse)
            {
                // The client takes its round trip as its time now, less the time it sent, less the time that the answer was held here
                writer.WriteEchoResponse(echoClientTime, (float)(now - echoReceivedTime));
                pendingEchoResponse = false;
            }

            // A fragment that doesn't fit starts the next packet, so the messages stay in their order
            while (sending.TryPeek(out var queue, out var message))
            {
                var sequence = nextMessageSequence++;
                var count = (message.Length + WireFormat.MaxFragmentDataSize - 1) / WireFormat.MaxFragmentDataSize;

                for (var index = 0; index < count; index++)
                {
                    var start = index * WireFormat.MaxFragmentDataSize;
                    var data = message.Slice(start, Math.Min(WireFormat.MaxFragmentDataSize, message.Length - start));

                    if (writer.Remaining < WireFormat.FragmentHeaderSize + data.Length)
                        SendSequenced(ref writer, now);

                    writer.WriteFragment(sequence, MessageId, (ushort)count, (ushort)index, queue, data);
                }

                sending.Dequeue();
            }

            SendSequenced(ref writer, now);

            nextSendTime = now + options.MinSendInterval;
        }

        /// <summary>
        /// Sends a packet with a sequence and a key of its own, keeps it for sending again, and starts the next one.
        /// </summary>
        private void SendSequenced(scoped ref PacketWriter writer, double now)
        {
            var sequence = ++highestSequenceSent;
            var length = writer.Finish(sequence, serverId, HeaderTime, options.Iteration, outboundKeys.Next());

            var datagram = SendBuffer.AsSpan(0, length);

            sent.Add(sequence, datagram, now);

            Transmit(datagram);

            writer = new PacketWriter(SendBuffer);
        }

        /// <summary>
        /// Sends a packet with a plain checksum, which repeats the last sequence used, and starts the next one.
        /// </summary>
        private void SendUnsequenced(scoped ref PacketWriter writer)
        {
            var length = writer.Finish(highestSequenceSent, serverId, HeaderTime, options.Iteration);

            Transmit(SendBuffer.AsSpan(0, length));

            writer = new PacketWriter(SendBuffer);
        }

        private void Transmit(ReadOnlySpan<byte> datagram)
        {
            PacketsSent++;

            transport.SendDatagram(datagram);
        }

        private static byte[] SendBuffer => sendBuffer ??= new byte[WireFormat.MaxDatagramSize];

        /// <summary>
        /// The low 16 bits of the server's time in whole seconds
        /// </summary>
        private ushort HeaderTime => unchecked((ushort)(long)host.ServerTime);
    }
}
