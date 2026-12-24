using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

using ACE.Common.Cryptography;
using ACE.Networking.Common;
using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Client.Protocol
{
    /// <summary>
    /// The client's side of a connection, with no socket and no clock of its own.
    /// It covers login, the connect handshake, checksums, acknowledgements and retransmission, fragments, and the retail client's timing.<para />
    /// The owner passes in received datagrams and the time, in seconds on any clock that only moves forward.
    /// Datagrams to send and whole messages come back through <see cref="IClientProtocolHost"/>.<para />
    /// Not thread-safe: calls must not overlap.
    /// </summary>
    public sealed class ClientProtocol : IMessageSender
    {
        /// <summary>
        /// The longest account or password that is taken, in bytes. Together they must still fit one packet.
        /// </summary>
        public const int MaxCredentialLength = 255;

        /// <summary>
        /// The version that the last retail client gives in its login request
        /// </summary>
        public const string RetailClientVersion = "1802";

        /// <summary>
        /// The priority that the retail client gives every message it sends.<para />
        /// retail: Proto_UI::SendBlob
        /// </summary>
        private const uint MessagePriority = 5;

        /// <summary>
        /// Headers that never start a packet on their own. They wait for a packet that is going out anyway.<para />
        /// retail: FlowQueue::TransmitNewPackets
        /// </summary>
        private const PacketHeaderFlags PiggybackOnly = PacketHeaderFlags.TimeSync | PacketHeaderFlags.EchoRequest | PacketHeaderFlags.EchoResponse | PacketHeaderFlags.Flow;

        /// <summary>
        /// Headers that give a packet a sequence of its own and an encrypted checksum, and that go out again with it. The others are disposable.<para />
        /// retail: NetPacket::AddOptionalHeader
        /// </summary>
        private const PacketHeaderFlags Sequenced = PiggybackOnly | PacketHeaderFlags.NetErrorDisconnect;

        private const int MaxSentBytes = 8 * 1024 * 1024;
        private const int RetainedSentBytes = 16 * 1024;

        /// <summary>
        /// The largest buffer for waiting messages that is kept once they have gone out
        /// </summary>
        private const int RetainedOutboundBytes = 16 * 1024;

        // Latin-1 matches Windows-1252, which retail uses, for everything but 0x80-0x9F, and needs no code page provider
        private static readonly Encoding encoding = Encoding.Latin1;

        /// <summary>
        /// A message waiting to be sent. Its bytes are in <see cref="outboundBytes"/>.
        /// </summary>
        private struct OutboundMessage
        {
            public int Offset;
            public int Length;
            public ushort Queue;
            public uint Sequence;
            public uint Id;

            public int FragmentCount => (Length + WireFormat.MaxFragmentDataSize - 1) / WireFormat.MaxFragmentDataSize;
        }

        private struct PlannedFragment
        {
            public OutboundMessage Message;
            public int Index;
        }

        /// <summary>
        /// One packet being put together: which of the waiting headers and fragments it will carry
        /// </summary>
        private sealed class PacketPlan
        {
            public PacketHeaderFlags Headers;
            public int Size;

            public readonly List<PlannedFragment> Fragments = new List<PlannedFragment>();
        }

        private struct FlowReport
        {
            public uint Bytes;
            public ushort Interval;
        }

        private struct EchoReply
        {
            public float RequestTime;
            public double ReceivedTime;
        }

        private readonly IClientProtocolHost host;
        private readonly byte[] account;
        private readonly byte[] password;
        private readonly byte[] clientVersion;

        private readonly byte[] sendBuffer = new byte[WireFormat.MaxDatagramSize];

        private readonly FragmentAssembler assembler = new FragmentAssembler(ushort.MaxValue, int.MaxValue);
        private readonly SentPacketStore sent = new SentPacketStore(MaxSentBytes, RetainedSentBytes);

        // Login
        private uint loginTimestamp;
        private int loginRequestsSent;
        private double lastLoginRequestTime;

        // From the connect request
        private ushort serverId;
        private ushort netId;
        private ushort iteration;
        private ulong cookie;
        private ISAAC outboundKeys;
        private InboundSequenceTracker inbound;

        private double lastConnectResponseTime;
        private double lastReceiveTime;

        /// <summary>
        /// retail: FlowQueue::FlowQueue starts highestIDSent_ at 1, so the first packet with a sequence of its own is number 2
        /// </summary>
        private uint highestSequenceSent = 1;

        /// <summary>
        /// Added to the local time, it gives the server's clock. Zero until the first TimeSync arrives.
        /// </summary>
        private double serverTimeOffset;

        private bool serverTimeKnown;

        /// <summary>
        /// When the last acknowledgement or request for retransmission was queued, on the server's clock.<para />
        /// retail: ReceiverData::timeStamp_
        /// </summary>
        private double ackTimestamp;

        private ushort localInterval = 1;
        private double nextIntervalTime;
        private ushort remoteInterval;
        private uint bytesReceived;

        // Waiting to be sent
        private bool pendingAck;
        private uint pendingAckSequence;
        private bool pendingTimeSync;
        private bool pendingEchoRequest;
        private readonly List<uint> pendingRetransmitRequest = new List<uint>();
        private readonly List<uint> pendingRetransmitReject = new List<uint>();
        private readonly List<uint> pendingResends = new List<uint>();
        private readonly Queue<EchoReply> pendingEchoResponses = new Queue<EchoReply>();
        private readonly Queue<FlowReport> pendingFlow = new Queue<FlowReport>();
        private readonly SendQueue<OutboundMessage> outbound = new SendQueue<OutboundMessage>();

        // The bytes of the messages in the send queue, one after the other. The room is free again once they have all gone out.
        private byte[] outboundBytes = Array.Empty<byte>();
        private int outboundUsed;

        // retail: Proto_UI::SendBlob numbers every message from one counter and stamps it from another. Both start at 1.
        private uint nextMessageSequence = 1;
        private ushort nextMessageStamp = 1;

        private readonly List<PacketPlan> plans = new List<PacketPlan>();
        private int planCount;

        private bool disconnecting;
        private ConnectionClosed closing;

        /// <exception cref="ArgumentException">The version, the account and the password don't fit in a login request.</exception>
        public ClientProtocol(IClientProtocolHost host, string account, string password, string clientVersion = RetailClientVersion)
        {
            ArgumentNullException.ThrowIfNull(host);
            ArgumentNullException.ThrowIfNull(account);
            ArgumentNullException.ThrowIfNull(password);
            ArgumentNullException.ThrowIfNull(clientVersion);

            this.host = host;
            this.account = encoding.GetBytes(account);
            this.password = encoding.GetBytes(password);
            this.clientVersion = encoding.GetBytes(clientVersion);

            if (this.account.Length > MaxCredentialLength || this.password.Length > MaxCredentialLength)
                throw new ArgumentException($"The account and password can each be at most {MaxCredentialLength} bytes.");

            // It fails here, and not on the first send, when they don't fit
            LoginRequestHeader.Write(sendBuffer.AsSpan(0, WireFormat.MaxPayloadSize), this.clientVersion, this.account, this.password, 0);
        }

        public ClientConnectionState State { get; private set; }

        /// <summary>
        /// The last round trip measured from an echo, in seconds.<para />
        /// retail: ClientNet::ProcessOptionalHeader
        /// </summary>
        public float? RoundTripTime { get; private set; }

        public long DatagramsSent { get; private set; }

        public long DatagramsReceived { get; private set; }

        /// <summary>
        /// Datagrams that were malformed, failed their checksum, arrived twice or weren't for this connection
        /// </summary>
        public long DatagramsDropped { get; private set; }

        /// <summary>
        /// Dropped datagrams whose checksum was wrong. On a sound connection there are none: a lost or repeated packet is not a damaged one.
        /// </summary>
        public long ChecksumFailures { get; private set; }

        /// <summary>
        /// Packets sent again because the server asked
        /// </summary>
        public long PacketsResent { get; private set; }

        /// <summary>
        /// The packets that the server has not acknowledged yet
        /// </summary>
        public int UnacknowledgedPackets => sent.Count;

        /// <summary>
        /// Messages still waiting for some of their fragments
        /// </summary>
        public int PartialMessages => assembler.PartialCount;

        /// <summary>
        /// The server's clock at a local time, in seconds: the time of the server's last TimeSync, counted on from there.
        /// Null until the first one arrives.<para />
        /// retail: Timer::cur_time, which ClientNet::HandleTimeSynch sets
        /// </summary>
        public double? GetServerTime(double now)
        {
            return serverTimeKnown ? now + serverTimeOffset : null;
        }

        private bool HasConnection => State == ClientConnectionState.Connecting || State == ClientConnectionState.Connected;

        /// <summary>
        /// Sends the first login request.
        /// </summary>
        /// <param name="unixTime">Seconds since 1970, which the login request carries</param>
        public void Start(double now, uint unixTime)
        {
            if (State != ClientConnectionState.NotStarted)
                throw new InvalidOperationException("The connection has already been started.");

            loginTimestamp = unixTime;

            SetState(ClientConnectionState.LoggingIn);

            Update(now);
        }

        /// <summary>
        /// When <see cref="Update"/> next needs to run, if nothing arrives and nothing is sent before. Infinity once the connection has closed.
        /// </summary>
        public double GetNextUpdateTime()
        {
            switch (State)
            {
                case ClientConnectionState.LoggingIn:
                    return lastLoginRequestTime + RetailTiming.LoginRequestInterval;

                case ClientConnectionState.Connecting:
                    return Math.Min(lastConnectResponseTime + RetailTiming.ConnectResponseInterval, lastReceiveTime + RetailTiming.ReceiveTimeout);

                case ClientConnectionState.Connected:
                    var ackDelay = inbound.MissingCount > 0 ? RetailTiming.RetransmitRequestInterval : RetailTiming.AckInterval;
                    var next = Math.Min(ackTimestamp - serverTimeOffset + ackDelay, lastReceiveTime + RetailTiming.ReceiveTimeout);

                    // Retail runs its send queue every frame while a header is held back, so its interval counter moves one step at a time.
                    // Counting several steps at once can skip a TimeSync, because of how retail tests for one being due.
                    if (pendingTimeSync || pendingEchoRequest || pendingEchoResponses.Count > 0 || pendingFlow.Count > 0)
                        next = Math.Min(next, nextIntervalTime);

                    return next;

                default:
                    return double.PositiveInfinity;
            }
        }

        /// <summary>
        /// Queues a copy of a message. It goes out with the next <see cref="Update"/> once connected.<para />
        /// Messages queued between two updates share packets, and leave in the retail client's order (<see cref="SendQueue{T}"/>).
        /// </summary>
        public void Send(GameMessageGroup queue, ReadOnlySpan<byte> message)
        {
            if (State == ClientConnectionState.Closed)
                throw new InvalidOperationException("The connection is closed.");

            if (message.IsEmpty)
                throw new ArgumentException("A message can't be empty.", nameof(message));

            if (queue <= GameMessageGroup.InvalidQueue || queue >= GameMessageGroup.QueueMax)
                throw new ArgumentOutOfRangeException(nameof(queue));

            if (message.Length > OutboundMessageQueue.MaxMessageLength)
                throw new ArgumentException("The message is too long to be sent in fragments.", nameof(message));

            // retail: Proto_UI::SendBlob marks the messages of these queues for the logon connection
            var logon = queue == GameMessageGroup.LoginQueue || queue == GameMessageGroup.DatabaseQueue || queue == GameMessageGroup.SecureLoginQueue;

            if (message.Length > outboundBytes.Length - outboundUsed)
                GrowOutboundBytes(message.Length);

            message.CopyTo(outboundBytes.AsSpan(outboundUsed));

            outbound.Insert(MessagePriority, new OutboundMessage
            {
                Offset = outboundUsed,
                Length = message.Length,
                Queue = (ushort)queue,
                Sequence = nextMessageSequence++,
                Id = (logon ? 0x23000000u : 0x03000000u) | nextMessageStamp++
            });

            outboundUsed += message.Length;
        }

        private void GrowOutboundBytes(int length)
        {
            var needed = (long)outboundUsed + length;

            if (needed > Array.MaxLength)
                throw new InvalidOperationException("Too many messages are waiting to be sent.");

            long size = Math.Max(outboundBytes.Length, 1024);

            while (size < needed)
                size *= 2;

            Array.Resize(ref outboundBytes, (int)Math.Min(size, Array.MaxLength));
        }

        private ReadOnlySpan<byte> GetFragment(in OutboundMessage message, int index)
        {
            var start = index * WireFormat.MaxFragmentDataSize;

            return outboundBytes.AsSpan(message.Offset + start, Math.Min(WireFormat.MaxFragmentDataSize, message.Length - start));
        }

        /// <summary>
        /// Tells the server that this client is leaving, and closes.<para />
        /// retail: ClientNet::LogOffServer
        /// </summary>
        public void LogOff()
        {
            if (State == ClientConnectionState.NotStarted || State == ClientConnectionState.Closed)
                return;

            if (HasConnection)
                SendDisconnect();

            Close(new ConnectionClosed(DisconnectReason.LoggedOff));
        }

        /// <summary>
        /// Closes without telling the server, for when the owner can no longer send or receive.
        /// </summary>
        public void Abort(DisconnectReason reason)
        {
            Close(new ConnectionClosed(reason));
        }

        /// <summary>
        /// Does whatever is due: the login request or the connect response again, acknowledgements, requests for retransmission,
        /// the messages that are waiting, and the receive timeout.
        /// </summary>
        public void Update(double now)
        {
            switch (State)
            {
                case ClientConnectionState.LoggingIn:
                    UpdateLogin(now);
                    break;

                case ClientConnectionState.Connecting:
                    // retail: ClientNet::ProcessConnection, state 4
                    if (now - lastConnectResponseTime > RetailTiming.ConnectResponseInterval)
                        SendConnectResponse(now);

                    if (now - lastReceiveTime > RetailTiming.ReceiveTimeout)
                    {
                        SendNetErrorDisconnect();
                        Close(new ConnectionClosed(DisconnectReason.TimedOut));
                    }

                    break;

                case ClientConnectionState.Connected:
                    UpdateConnected(now);
                    break;
            }
        }

        /// <summary>
        /// Takes one datagram from the server, then does whatever is due.
        /// </summary>
        /// <returns>Why the datagram was not acted on, or <see cref="DropReason.None"/></returns>
        public DropReason OnDatagram(ReadOnlySpan<byte> datagram, double now)
        {
            if (State == ClientConnectionState.NotStarted || State == ClientConnectionState.Closed)
                return DropReason.NotConnected;

            DatagramsReceived++;

            var reason = InboundPacket.TryParse(datagram, out var packet) ? Accept(packet, now) : DropReason.Malformed;

            if (reason != DropReason.None)
            {
                DatagramsDropped++;

                if (reason == DropReason.BadChecksum)
                    ChecksumFailures++;

                return reason;
            }

            Update(now);

            return DropReason.None;
        }

        private DropReason Accept(in InboundPacket packet, double now)
        {
            if (packet.Has(PacketHeaderFlags.ConnectRequest))
                return HandleConnectRequest(packet, now);

            if (!HasConnection)
                return DropReason.NotConnected;

            // retail: SharedNet::ProcessPacket drops a packet with another server's id or another connection's iteration
            if (packet.Id != serverId || packet.Iteration != iteration)
                return DropReason.OtherConnection;

            var encrypted = packet.Has(PacketHeaderFlags.EncryptedChecksum);

            if (packet.Sequence == 0)
            {
                if (encrypted || !packet.IsPlainChecksumValid)
                    return DropReason.BadChecksum;
            }
            else
            {
                // retail: SharedNet::SeqIDSanityCheck
                if (inbound.IsOutOfReach(packet.Sequence, encrypted))
                    return DropReason.SequenceOutOfRange;

                // Retail takes the sequence and the key before it checks the checksum, and asks for a packet that then fails again,
                // with every packet up to it (SharedNet::ProcessNewSeqNum, SharedNet::ProcessPacket). Checked first, a bad packet changes nothing.
                if (encrypted)
                {
                    if (!inbound.TryPeekKey(packet.Sequence, out var key))
                        return DropReason.Duplicate;

                    if (packet.ChecksumKey != key)
                        return DropReason.BadChecksum;
                }
                else if (!packet.IsPlainChecksumValid)
                    return DropReason.BadChecksum;

                inbound.Accept(packet.Sequence, encrypted);
            }

            // retail: SharedNet::ProcessPacket
            if (remoteInterval == 0 || IsNewer(packet.Time, remoteInterval))
            {
                // retail: SharedNet::ProcessNewRemoteInterval reports what arrived during the interval that just ended
                if (remoteInterval != 0)
                    pendingFlow.Enqueue(new FlowReport { Bytes = bytesReceived, Interval = remoteInterval });

                remoteInterval = packet.Time;
                bytesReceived = 0;
            }

            bytesReceived += (uint)(packet.Size + WireFormat.HeaderSize);
            lastReceiveTime = now;

            ProcessOptionalHeaders(packet, now);

            if (State == ClientConnectionState.Closed)
                return DropReason.None;

            // retail: ClientNet::ProcessPacket. The first packet after the connect request means that the server took the response.
            // The host hears of it before it gets that packet's messages, so that it can answer them.
            if (State == ClientConnectionState.Connecting)
                SetState(ClientConnectionState.Connected);

            // No key stands behind a plain checksum, so messages are taken only from the packets that have one. Servers send them in no other.
            if (encrypted)
            {
                foreach (var fragment in packet.GetFragments())
                {
                    // retail: PacketController::AddReceivedBlobToQueue rejects queue 0 and anything from 12 up
                    if (fragment.Queue == 0 || fragment.Queue >= WireFormat.QueueCount)
                        continue;

                    if (assembler.Add(fragment, out var message) != FragmentResult.Complete)
                        continue;

                    host.OnMessage((GameMessageGroup)fragment.Queue, message);

                    if (State == ClientConnectionState.Closed)
                        return DropReason.None;
                }
            }

            return DropReason.None;
        }

        /// <summary>
        /// retail: ClientNet::HandleConnectionRequest
        /// </summary>
        private DropReason HandleConnectRequest(in InboundPacket packet, double now)
        {
            if (packet.Sequence != 0 || packet.Has(PacketHeaderFlags.EncryptedChecksum) || !packet.IsPlainChecksumValid)
                return DropReason.BadChecksum;

            // A repeat of the request for the connection that this already has changes nothing. A newer iteration replaces the connection.
            if (HasConnection && !IsNewer(packet.Iteration, iteration))
                return DropReason.Duplicate;

            var request = ConnectRequestHeader.Read(packet.ConnectRequest);

            cookie = request.Cookie;
            netId = (ushort)request.NetId;

            serverId = packet.Id;
            iteration = packet.Iteration;
            remoteInterval = packet.Time;
            bytesReceived = 0;

            inbound = new InboundSequenceTracker(request.ServerSeed, InboundSequenceTracker.RetailMaxSequenceGap, InboundSequenceTracker.RetailMaxMissing);
            outboundKeys = new ISAAC(BitConverter.GetBytes(request.ClientSeed));

            sent.Clear();
            assembler.Clear();

            highestSequenceSent = 1;
            localInterval = 1;
            nextIntervalTime = now;
            ackTimestamp = now + serverTimeOffset;
            lastReceiveTime = now;

            pendingAck = false;
            pendingTimeSync = false;
            pendingEchoRequest = false;
            pendingRetransmitRequest.Clear();
            pendingRetransmitReject.Clear();
            pendingResends.Clear();
            pendingEchoResponses.Clear();
            pendingFlow.Clear();

            SetState(ClientConnectionState.Connecting);

            SendConnectResponse(now);

            return DropReason.None;
        }

        /// <summary>
        /// retail: SharedNet::ProcessOptionalHeader, ClientNet::ProcessOptionalHeader
        /// </summary>
        private void ProcessOptionalHeaders(in InboundPacket packet, double now)
        {
            // Referral, ServerSwitch and LogonServerAddr move a client between servers.
            // That is not supported and not planned: ACE runs as one server and never sends them, so they are read and ignored.

            if (packet.Has(PacketHeaderFlags.RequestRetransmit))
            {
                for (var i = 0; i < packet.RetransmitRequest.Count; i++)
                {
                    var sequence = packet.RetransmitRequest[i];

                    if (!pendingResends.Contains(sequence))
                        pendingResends.Add(sequence);
                }
            }

            if (packet.Has(PacketHeaderFlags.RejectRetransmit))
            {
                for (var i = 0; i < packet.RetransmitReject.Count; i++)
                    inbound.Forget(packet.RetransmitReject[i]);
            }

            if (packet.Has(PacketHeaderFlags.AckSequence) && packet.AckSequence != 0)
                sent.Acknowledge(packet.AckSequence, now);

            if (packet.Has(PacketHeaderFlags.NetError))
            {
                // retail: ClientNet::ProcessOptionalHeader logs off and reports that the server died
                if (State == ClientConnectionState.Connected)
                    SendDisconnect();

                Close(new ConnectionClosed(DisconnectReason.ServerError, packet.NetErrorStringId, packet.NetErrorTableId));

                return;
            }

            if (packet.Has(PacketHeaderFlags.NetErrorDisconnect) && !disconnecting)
            {
                // The reply goes out with the next flush.
                // retail: FlowQueue::Empty, connection state 6
                disconnecting = true;
                closing = new ConnectionClosed(DisconnectReason.ServerDisconnected, packet.NetErrorDisconnectStringId, packet.NetErrorDisconnectTableId);
            }

            // With a time that is not a number, there would be no telling when the next update is due.
            // retail: ClientNet::HandleTimeSynch sets the client's clock to the server's
            if (packet.Has(PacketHeaderFlags.TimeSync) && double.IsFinite(packet.TimeSync))
            {
                serverTimeOffset = packet.TimeSync - now;
                serverTimeKnown = true;
            }

            // The answer waits for a packet to ride on, and says how long it waited.
            // Retail servers and ACE don't send echo requests, but the retail client answers one.
            // retail: SharedNet::ProcessOptionalHeader, CEchoResponseHeader::CreateFromData
            if (packet.Has(PacketHeaderFlags.EchoRequest))
                pendingEchoResponses.Enqueue(new EchoReply { RequestTime = packet.EchoRequestTime, ReceivedTime = now });

            if (packet.Has(PacketHeaderFlags.EchoResponse))
                RoundTripTime = (float)now - packet.EchoResponseTime - packet.EchoResponseHoldingTime;

            // Flow from the server is ignored, as in retail
        }

        /// <summary>
        /// retail: ClientNet::LogonUseTime
        /// </summary>
        private void UpdateLogin(double now)
        {
            if (loginRequestsSent != 0 && now - lastLoginRequestTime < RetailTiming.LoginRequestInterval)
                return;

            if (loginRequestsSent >= RetailTiming.LoginRequestAttempts)
            {
                Close(new ConnectionClosed(DisconnectReason.LoginTimedOut));

                return;
            }

            loginRequestsSent++;
            lastLoginRequestTime = now;

            Span<byte> loginRequest = stackalloc byte[WireFormat.MaxPayloadSize];

            var length = LoginRequestHeader.Write(loginRequest, clientVersion, account, password, loginTimestamp);

            // retail: ClientNet::SendLoginRequest. Every field of the header is zero.
            var writer = new PacketWriter(sendBuffer);

            writer.WriteLoginRequest(loginRequest.Slice(0, length));

            Transmit(writer.Finish(sequence: 0, id: 0, time: 0, iteration: 0), ServerPort.Primary);
        }

        private void UpdateConnected(double now)
        {
            if (!disconnecting)
            {
                var serverTime = now + serverTimeOffset;

                if (inbound.MissingCount > 0)
                {
                    // retail: SharedNet::EnqueueNaks
                    if (serverTime - ackTimestamp > RetailTiming.RetransmitRequestInterval)
                    {
                        Span<uint> missing = stackalloc uint[RetailTiming.MaxRetransmitRequestIds];

                        var count = inbound.CopyMissing(missing);

                        pendingRetransmitRequest.Clear();

                        for (var i = 0; i < count; i++)
                            pendingRetransmitRequest.Add(missing[i]);

                        ackTimestamp = serverTime;
                    }
                }
                else if (serverTime - ackTimestamp >= RetailTiming.AckInterval)
                {
                    // retail: SharedNet::EnqueuePak
                    pendingAck = true;
                    pendingAckSequence = inbound.Highest;
                    ackTimestamp = serverTime;
                }

                if (now - lastReceiveTime > RetailTiming.ReceiveTimeout)
                {
                    disconnecting = true;
                    closing = new ConnectionClosed(DisconnectReason.TimedOut);
                }
            }

            SendResends(now);
            SendNewPackets(now);

            if (disconnecting)
            {
                SendNetErrorDisconnect();
                Close(closing);

                return;
            }

            AdvanceLocalInterval(now);
        }

        /// <summary>
        /// Counts the half-second intervals that have passed.
        /// Retail does this only when its send queue runs, so the counter in its packets catches up in steps too.<para />
        /// retail: FlowQueue::Empty, ClientFlowQueue::IncrementLocalInterval
        /// </summary>
        private void AdvanceLocalInterval(double now)
        {
            if (now <= nextIntervalTime)
                return;

            var count = 0;

            do
            {
                nextIntervalTime += RetailTiming.LocalInterval;
                count++;
            }
            while (now > nextIntervalTime);

            if (Reaches(localInterval, count, RetailTiming.TimeSyncIntervals))
            {
                pendingTimeSync = true;
                pendingEchoRequest = true;
            }

            if (Reaches(localInterval, count, RetailTiming.KeepAliveIntervals))
                SendKeepAlive();

            localInterval = (ushort)(localInterval + count);
        }

        /// <summary>
        /// True when adding <paramref name="count"/> to <paramref name="interval"/> lands on, or passes, a value one more than a multiple of <paramref name="period"/>.
        /// The test is retail's, quirks included.
        /// </summary>
        private static bool Reaches(int interval, int count, int period)
        {
            var after = (interval + count) % period;

            return after == 1 || count >= period || (after > 0 && after < interval % period);
        }

        /// <summary>
        /// Sends again what the server asked for. A sequence that is no longer kept is refused instead.<para />
        /// retail: RecipientData::ProcessNaks, FlowQueue::TransmitAcks
        /// </summary>
        private void SendResends(double now)
        {
            foreach (var sequence in pendingResends)
            {
                if (!sent.TryGet(sequence, out var kept, out var sentTime) || !InboundPacket.TryParse(kept, out var packet))
                {
                    if (!pendingRetransmitReject.Contains(sequence))
                        pendingRetransmitReject.Add(sequence);

                    continue;
                }

                // The same sequence and key. Acknowledgements and requests are left out, and the headers that tell a time get fresh values.
                // retail: FlowQueue::DequeueAck, SentPacketStore::AddSentPacket
                var writer = new PacketWriter(sendBuffer);

                if (packet.Has(PacketHeaderFlags.NetErrorDisconnect))
                    writer.WriteNetErrorDisconnect(packet.NetErrorDisconnectStringId, packet.NetErrorDisconnectTableId);

                if (packet.Has(PacketHeaderFlags.TimeSync))
                    writer.WriteTimeSync(now + serverTimeOffset);

                if (packet.Has(PacketHeaderFlags.EchoRequest))
                    writer.WriteEchoRequest((float)now);

                // The answer has been held for longer by now
                if (packet.Has(PacketHeaderFlags.EchoResponse))
                    writer.WriteEchoResponse(packet.EchoResponseTime, packet.EchoResponseHoldingTime + (float)(now - sentTime));

                if (packet.Has(PacketHeaderFlags.Flow))
                    writer.WriteFlow(packet.FlowBytes, packet.FlowInterval);

                if (!packet.Fragments.IsEmpty)
                    writer.WriteFragments(packet.Fragments);

                Transmit(writer.Finish(packet.Sequence, netId, localInterval, iteration, packet.ChecksumKey, retransmission: true), ServerPort.Primary);

                PacketsResent++;
            }

            pendingResends.Clear();
        }

        /// <summary>
        /// Packs the waiting headers and fragments into as few packets as they fit in, and sends them.<para />
        /// retail: FlowQueue::CoalesceData, FlowQueue::TransmitNewPackets
        /// </summary>
        private void SendNewPackets(double now)
        {
            planCount = 0;

            // Headers first, in ascending flag order. Each goes in the first packet with room that doesn't have one of its kind already.
            if (pendingRetransmitRequest.Count > 0)
                PlanHeader(PacketHeaderFlags.RequestRetransmit, 4 + pendingRetransmitRequest.Count * 4);

            var rejects = Math.Min(pendingRetransmitReject.Count, RetailTiming.MaxRetransmitRequestIds);

            if (rejects > 0)
                PlanHeader(PacketHeaderFlags.RejectRetransmit, 4 + rejects * 4);

            if (pendingAck)
                PlanHeader(PacketHeaderFlags.AckSequence, WireFormat.AckSequenceSize);

            if (pendingTimeSync)
                PlanHeader(PacketHeaderFlags.TimeSync, WireFormat.TimeSyncSize);

            if (pendingEchoRequest)
                PlanHeader(PacketHeaderFlags.EchoRequest, WireFormat.EchoRequestSize);

            for (var i = 0; i < pendingEchoResponses.Count; i++)
                PlanHeader(PacketHeaderFlags.EchoResponse, WireFormat.EchoResponseSize);

            for (var i = 0; i < pendingFlow.Count; i++)
                PlanHeader(PacketHeaderFlags.Flow, WireFormat.FlowSize);

            // A packet with fragments is never held back, so every queued message goes out
            while (outbound.TryRemoveMin(out var message))
            {
                for (var i = 0; i < message.FragmentCount; i++)
                    PlanFragment(message, i);
            }

            var sentHeaders = PacketHeaderFlags.None;

            for (var i = 0; i < planCount; i++)
            {
                var plan = plans[i];

                // A last packet with nothing but TimeSync, EchoRequest, EchoResponse or Flow waits for something to ride with.
                // retail: FlowQueue::TransmitNewPackets
                if (i == planCount - 1 && plan.Fragments.Count == 0 && (plan.Headers & ~PiggybackOnly) == 0)
                    break;

                SendPlanned(plan, rejects, now);

                sentHeaders |= plan.Headers;
            }

            // Every message taken from the queue is in a packet by now. A host may have queued another from inside a send.
            if (outbound.Count == 0)
            {
                outboundUsed = 0;

                if (outboundBytes.Length > RetainedOutboundBytes)
                    outboundBytes = Array.Empty<byte>();
            }

            if ((sentHeaders & PacketHeaderFlags.RequestRetransmit) != 0)
                pendingRetransmitRequest.Clear();

            if ((sentHeaders & PacketHeaderFlags.RejectRetransmit) != 0)
                pendingRetransmitReject.RemoveRange(0, rejects);

            if ((sentHeaders & PacketHeaderFlags.AckSequence) != 0)
                pendingAck = false;

            if ((sentHeaders & PacketHeaderFlags.TimeSync) != 0)
                pendingTimeSync = false;

            if ((sentHeaders & PacketHeaderFlags.EchoRequest) != 0)
                pendingEchoRequest = false;
        }

        private void SendPlanned(PacketPlan plan, int rejects, double now)
        {
            var writer = new PacketWriter(sendBuffer);

            if ((plan.Headers & PacketHeaderFlags.RequestRetransmit) != 0)
                writer.WriteRetransmitRequest(CollectionsMarshal.AsSpan(pendingRetransmitRequest));

            if ((plan.Headers & PacketHeaderFlags.RejectRetransmit) != 0)
                writer.WriteRetransmitReject(CollectionsMarshal.AsSpan(pendingRetransmitReject).Slice(0, rejects));

            if ((plan.Headers & PacketHeaderFlags.AckSequence) != 0)
                writer.WriteAck(pendingAckSequence);

            if ((plan.Headers & PacketHeaderFlags.TimeSync) != 0)
                writer.WriteTimeSync(now + serverTimeOffset);

            if ((plan.Headers & PacketHeaderFlags.EchoRequest) != 0)
                writer.WriteEchoRequest((float)now);

            if ((plan.Headers & PacketHeaderFlags.EchoResponse) != 0)
            {
                var reply = pendingEchoResponses.Dequeue();

                writer.WriteEchoResponse(reply.RequestTime, (float)(now - reply.ReceivedTime));
            }

            if ((plan.Headers & PacketHeaderFlags.Flow) != 0)
            {
                var flow = pendingFlow.Dequeue();

                writer.WriteFlow(flow.Bytes, flow.Interval);
            }

            foreach (var planned in plan.Fragments)
            {
                var message = planned.Message;

                writer.WriteFragment(message.Sequence, message.Id, (ushort)message.FragmentCount, (ushort)planned.Index, message.Queue, GetFragment(message, planned.Index));
            }

            // Fragments, or a header that isn't disposable, give the packet a sequence of its own and an encrypted checksum.
            // Anything else repeats the last sequence sent, in the clear.
            // retail: NetPacket::AddOptionalHeader, FlowQueue::TransmitNewPackets
            if (plan.Fragments.Count == 0 && (plan.Headers & Sequenced) == 0)
            {
                Transmit(writer.Finish(highestSequenceSent, netId, localInterval, iteration), ServerPort.Primary);

                return;
            }

            var sequence = ++highestSequenceSent;
            var length = writer.Finish(sequence, netId, localInterval, iteration, outboundKeys.Next());

            sent.Add(sequence, sendBuffer.AsSpan(0, length), now);

            Transmit(length, ServerPort.Primary);
        }

        private void PlanHeader(PacketHeaderFlags flag, int size)
        {
            for (var i = 0; i < planCount; i++)
            {
                var plan = plans[i];

                if ((plan.Headers & flag) == 0 && plan.Size + size <= WireFormat.MaxPayloadSize)
                {
                    plan.Headers |= flag;
                    plan.Size += size;

                    return;
                }
            }

            var added = AddPlan();

            added.Headers = flag;
            added.Size = size;
        }

        private void PlanFragment(in OutboundMessage message, int index)
        {
            var size = WireFormat.FragmentHeaderSize + GetFragment(message, index).Length;

            PacketPlan target = null;

            for (var i = 0; i < planCount && target == null; i++)
            {
                if (plans[i].Size + size <= WireFormat.MaxPayloadSize)
                    target = plans[i];
            }

            if (target == null)
                target = AddPlan();

            target.Size += size;
            target.Fragments.Add(new PlannedFragment { Message = message, Index = index });
        }

        private PacketPlan AddPlan()
        {
            if (planCount == plans.Count)
                plans.Add(new PacketPlan());

            var plan = plans[planCount++];

            plan.Headers = PacketHeaderFlags.None;
            plan.Size = 0;
            plan.Fragments.Clear();

            return plan;
        }

        /// <summary>
        /// retail: ClientNet::SendConnectAck. It goes to the server's second port.
        /// </summary>
        private void SendConnectResponse(double now)
        {
            lastConnectResponseTime = now;

            var writer = new PacketWriter(sendBuffer);

            writer.WriteConnectResponse(cookie);

            Transmit(writer.Finish(sequence: 0, netId, time: 0, iteration), ServerPort.Secondary);
        }

        /// <summary>
        /// retail: ClientFlowQueue::IncrementLocalInterval. It goes to the second port, with every field of the header zero.
        /// </summary>
        private void SendKeepAlive()
        {
            var writer = new PacketWriter(sendBuffer);

            writer.WriteCommand(command: 1, parameter: 0);

            Transmit(writer.Finish(sequence: 0, id: 0, time: 0, iteration: 0), ServerPort.Secondary);
        }

        /// <summary>
        /// retail: ClientNet::LogOffServer
        /// </summary>
        private void SendDisconnect()
        {
            var writer = new PacketWriter(sendBuffer);

            writer.WriteDisconnect();

            Transmit(writer.Finish(sequence: 0, netId, time: 0, iteration), ServerPort.Primary);
        }

        /// <summary>
        /// The last packet of a connection that the server ended or that timed out: an empty NetError, with a sequence of its own.<para />
        /// retail: FlowQueue::Empty, connection state 6
        /// </summary>
        private void SendNetErrorDisconnect()
        {
            var writer = new PacketWriter(sendBuffer);

            writer.WriteNetErrorDisconnect(0, 0);

            Transmit(writer.Finish(++highestSequenceSent, netId, localInterval, iteration, outboundKeys.Next()), ServerPort.Primary);
        }

        private void Transmit(int length, ServerPort port)
        {
            DatagramsSent++;

            host.SendDatagram(sendBuffer.AsSpan(0, length), port);
        }

        private void SetState(ClientConnectionState state)
        {
            State = state;

            host.OnStateChanged(state, default);
        }

        private void Close(ConnectionClosed closed)
        {
            if (State == ClientConnectionState.Closed)
                return;

            State = ClientConnectionState.Closed;

            assembler.Clear();
            sent.Clear();

            host.OnStateChanged(ClientConnectionState.Closed, closed);
        }

        /// <summary>
        /// True when the 16-bit counter <paramref name="a"/> comes after <paramref name="b"/>, allowing for wraparound.
        /// </summary>
        private static bool IsNewer(ushort a, ushort b)
        {
            return (short)(a - b) > 0;
        }
    }
}
