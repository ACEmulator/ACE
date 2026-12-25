using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

using Microsoft.Extensions.Logging;

using ACE.Common.Cryptography;
using ACE.Common.Logging;
using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Network.Enum;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Handlers;
using ACE.Server.Network.Managers;
using ACE.Server.Network.Packets;

namespace ACE.Server.Network
{
    public class NetworkSession
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static readonly ILogger packetLog = LogManager.GetLogger("Packets");

        private const int minimumTimeBetweenBundles = 5; // 5ms
        private const int timeBetweenTimeSync = 20000; // 20s
        private const int timeBetweenAck = 2000; // 2s

        private readonly Session session;
        private readonly ConnectionListener connectionC2S; // This is the connection the client transmits on. In retail this would be port 9000 for GLS; For world servers, examples would be port 9002 / 9004 / 9006 / 9008.
        private readonly ConnectionListener connectionS2C; // This is the connection the server transmits on. In retail this would be port 9001 for GLS; For world servers, examples would be port 9003 / 9005 / 9007 / 9009.

        private readonly Object[] currentBundleLocks = new Object[(int)GameMessageGroup.QueueMax];
        // Producers publish under the group lock. Only the consumer swapping
        // out that bundle can clear the flag, under the same lock.
        private readonly bool[] pendingMessages = new bool[(int)GameMessageGroup.QueueMax];
        private readonly NetworkBundle[] currentBundles = new NetworkBundle[(int)GameMessageGroup.QueueMax];

        /// <summary>
        /// For each group, a bundle that was sent and emptied, for Update to swap in next. It is read and written under the group's lock.
        /// </summary>
        private readonly NetworkBundle[] spareBundles = new NetworkBundle[(int)GameMessageGroup.QueueMax];

        /// <summary>
        /// A bundle that held more messages than this is not kept as a spare: its queue would keep the room for them.
        /// </summary>
        private const int maxMessagesOfSpareBundle = 32;

        private ConcurrentDictionary<uint, ClientPacket> outOfOrderPackets = new ConcurrentDictionary<uint, ClientPacket>();
        private ConcurrentDictionary<uint, MessageBuffer> partialFragments = new ConcurrentDictionary<uint, MessageBuffer>();
        private ConcurrentDictionary<uint, ClientMessage> outOfOrderFragments = new ConcurrentDictionary<uint, ClientMessage>();

        /// <summary>
        /// The most fragments a session holds for messages it cannot handle yet: split messages with fragments still to come, and complete messages that wait for an earlier one.<para />
        /// A client with a backlog sends its oldest message first and the others newest first, so the whole backlog waits here until its last packet arrives.
        /// The largest in the retail captures is 2,257 messages, requests for dat files.
        /// </summary>
        private const int MaxHeldFragments = 16384;

        private int heldFragments;

        private DateTime nextSend = DateTime.UtcNow;

        // Resync will be started after ConnectResponse, and should immediately be sent then, so no delay here.
        // Fun fact: even though we send the server time in the ConnectRequest, client doesn't seem to use it?  Therefore we must TimeSync early so client doesn't see a skew when we send it later.
        public bool sendResync;
        private DateTime nextResync = DateTime.UtcNow;

        // Ack should be sent after a 2 second delay, so start enabled with the delay.
        // Sending this too early seems to cause issues with clients disconnecting.
        private bool sendAck = true;
        private DateTime nextAck = DateTime.UtcNow.AddMilliseconds(timeBetweenAck);

        private uint lastReceivedPacketSequence = 1;
        private uint lastReceivedFragmentSequence;

        /// <summary>
        /// This is referenced from many threads:<para />
        /// ConnectionListener.OnDataReceieve()->Session.HandlePacket()->This.HandlePacket(packet), This path can come from any client or other thinkable object.<para />
        /// WorldManager.UpdateWorld()->Session.Update(lastTick)->This.Update(lastTick)
        /// </summary>
        private readonly ConcurrentDictionary<uint /*seq*/, WirePacket> cachedPackets = new ConcurrentDictionary<uint /*seq*/, WirePacket>();

        private static readonly TimeSpan cachedPacketPruneInterval = TimeSpan.FromSeconds(5);
        private DateTime lastCachedPacketPruneTime;
        /// <summary>
        /// Number of seconds to retain cachedPackets
        /// </summary>
        private const int cachedPacketRetentionTime = 120;

        /// <summary>
        /// This is referenced by multiple thread:<para />
        /// [ConnectionListener Thread + 0] WorldManager.ProcessPacket()->SendLoginRequestReject()<para />
        /// [ConnectionListener Thread + 0] WorldManager.ProcessPacket()->Session.ProcessPacket()->NetworkSession.ProcessPacket()->DoRequestForRetransmission()<para />
        /// [ConnectionListener Thread + 1] WorldManager.ProcessPacket()->Session.ProcessPacket()->NetworkSession.ProcessPacket()-> ... AuthenticationHandler<para />
        /// [World Manager Thread] WorldManager.UpdateWorld()->Session.Update(lastTick)->This.Update(lastTick)<para />
        /// </summary>
        private readonly ConcurrentQueue<WirePacket> packetQueue = new ConcurrentQueue<WirePacket>();

        /// <summary>
        /// The ConnectRequest that answered the client's LoginRequest. It is kept so that it can be sent again.
        /// </summary>
        private WirePacket connectRequest;
        private bool connectRequestSent;
        private volatile bool resendConnectRequest;

        /// <summary>
        /// True once this session has taken a LoginRequest.<para />
        /// The client repeats its LoginRequest every 2 seconds until it sees a ConnectRequest, and only the first one starts a login.
        /// </summary>
        public bool LoginRequestReceived { get; private set; }

        public readonly SessionConnectionData ConnectionData = new SessionConnectionData();

        /// <summary>
        /// Stores the tick value for the when an active session will timeout. If this value is in the past, the session is dead/inactive.
        /// </summary>
        public long TimeoutTick { get; set; }

        public ushort ClientId { get; }
        public ushort ServerId { get; }

        public NetworkSession(Session session, ConnectionListener connectionListener, ushort clientId, ushort serverId)
        {
            this.session = session;
            connectionC2S = connectionListener;
            connectionS2C = SocketManager.GetMatchedConnectionListener(connectionC2S);

            ClientId = clientId;
            ServerId = serverId;

            // New network auth session timeouts will always be low.
            TimeoutTick = DateTime.UtcNow.AddSeconds(AuthenticationHandler.DefaultAuthTimeout).Ticks;

            for (int i = 0; i < currentBundles.Length; i++)
            {
                currentBundleLocks[i] = new object();
                currentBundles[i] = new NetworkBundle();
            }
        }

        // Broadcasts often enqueue the same message for many sessions. Avoid
        // allocating a params array for every recipient.
        internal void EnqueueSend(GameMessage message)
        {
            if (!isReleased)
                EnqueueMessage(message);
        }

        public void EnqueueSend(params GameMessage[] messages)
        {
            if (isReleased)
                return;

            foreach (var message in messages)
                EnqueueMessage(message);
        }

        public void EnqueueSend(IEnumerable<GameMessage> messages)
        {
            if (isReleased)
                return;

            foreach (var message in messages)
                EnqueueMessage(message);
        }

        private void EnqueueMessage(GameMessage message)
        {
            var group = (int)message.Group;
            lock (currentBundleLocks[group])
            {
                var bundle = currentBundles[group];
                bundle.EncryptedChecksum = true;
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Enqueuing Message {Opcode}", session.LoggingIdentifier, message.Opcode);
                bundle.Enqueue(message);
                Volatile.Write(ref pendingMessages[group], true);
            }
        }

        /// <summary>
        /// Enqueues a ServerPacket for sending to this client.
        /// Currently this is only used publicly once during login.  If that changes it's thread safety should be re
        /// </summary>
        /// <param name="packets"></param>
        public void EnqueueSend(params ServerPacket[] packets)
        {
            if (isReleased) // Session has been removed
                return;

            foreach (var packet in packets)
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Enqueuing Packet {HashCode}", session.LoggingIdentifier, packet.GetHashCode());

                // From here on the packet is the bytes of its datagram. A change made to the ServerPacket after this call is not sent.
                var wirePacket = packet.ToWirePacket();

                if (packet is PacketOutboundConnectRequest)
                    connectRequest = wirePacket;

                packetQueue.Enqueue(wirePacket);
            }
        }

        /// <summary>
        /// Sends this session's ConnectRequest again, unchanged, on the next Update.<para />
        /// This is the answer to a LoginRequest that the client repeats while the session waits for its ConnectResponse.
        /// </summary>
        public void ResendConnectRequest()
        {
            // The client is still there, so the handshake gets its full time again
            TimeoutTick = DateTime.UtcNow.AddSeconds(AuthenticationHandler.DefaultAuthTimeout).Ticks;

            resendConnectRequest = true;
        }

        /// <summary>
        /// Prunes the cachedPackets dictionary
        /// Checks if we should send the current bundle and then flushes all pending packets.
        /// </summary>
        public void Update()
        {
            if (isReleased) // Session has been removed
                return;

            if (DateTime.UtcNow - lastCachedPacketPruneTime > cachedPacketPruneInterval)
                PruneCachedPackets();

            for (int i = 0; i < currentBundles.Length; i++)
            {
                NetworkBundle bundleToSend = null;

                var group = (GameMessageGroup)i;

                // The header queue can have work without any game message.
                if (group != GameMessageGroup.InvalidQueue && !Volatile.Read(ref pendingMessages[i]))
                    continue;

                var currentBundleLock = currentBundleLocks[i];
                lock (currentBundleLock)
                {
                    var currentBundle = currentBundles[i];

                    if (group == GameMessageGroup.InvalidQueue)
                    {
                        if (sendResync && !currentBundle.TimeSync && DateTime.UtcNow > nextResync)
                        {
                            if (packetLog.IsEnabled(LogLevel.Debug))
                                packetLog.LogDebug("[{LoggingIdentifier}] Setting to send TimeSync packet", session.LoggingIdentifier);
                            currentBundle.TimeSync = true;
                            currentBundle.EncryptedChecksum = true;
                            nextResync = DateTime.UtcNow.AddMilliseconds(timeBetweenTimeSync);
                        }

                        if (sendAck && !currentBundle.SendAck && DateTime.UtcNow > nextAck)
                        {
                            if (packetLog.IsEnabled(LogLevel.Debug))
                                packetLog.LogDebug("[{LoggingIdentifier}] Setting to send ACK packet", session.LoggingIdentifier);
                            currentBundle.SendAck = true;
                            nextAck = DateTime.UtcNow.AddMilliseconds(timeBetweenAck);
                        }

                        if (currentBundle.NeedsSending && DateTime.UtcNow >= nextSend)
                        {
                            if (packetLog.IsEnabled(LogLevel.Debug))
                                packetLog.LogDebug("[{LoggingIdentifier}] Swapping bundle", session.LoggingIdentifier);
                            // Swap out bundle so we can process it
                            bundleToSend = currentBundle;
                            currentBundles[i] = spareBundles[i] ?? new NetworkBundle();
                            spareBundles[i] = null;
                        }
                    }
                    else
                    {
                        if (currentBundle.NeedsSending && DateTime.UtcNow >= nextSend)
                        {
                            if (packetLog.IsEnabled(LogLevel.Debug))
                                packetLog.LogDebug("[{LoggingIdentifier}] Swapping bundle", session.LoggingIdentifier);
                            // Swap out bundle so we can process it
                            bundleToSend = currentBundle;
                            currentBundles[i] = spareBundles[i] ?? new NetworkBundle();
                            spareBundles[i] = null;
                            Volatile.Write(ref pendingMessages[i], false);
                        }
                    }
                }

                // Send our bundle if we have one
                // We should be able to execute this outside the lock as Sending is single threaded
                // and all future writes from other threads will go to the new bundle
                if (bundleToSend != null)
                {
                    var keepAsSpare = bundleToSend.MessageCount <= maxMessagesOfSpareBundle;

                    SendBundle(bundleToSend, group);
                    nextSend = DateTime.UtcNow.AddMilliseconds(minimumTimeBetweenBundles);

                    // No other thread has this bundle: EnqueueSend and FlagEcho take the group's bundle under the lock, and since the swap that is another one.
                    // It is handed back under the lock, because Update can run on a second thread (NetworkManager.SendLoginRequestReject calls it from the receive thread).
                    if (keepAsSpare)
                    {
                        bundleToSend.Reset();

                        lock (currentBundleLock)
                            spareBundles[i] ??= bundleToSend;
                    }
                }
            }

            if (resendConnectRequest)
            {
                resendConnectRequest = false;

                // If the first one has not gone out yet, FlushPackets sends it below and that is enough
                if (connectRequestSent && session.State == SessionState.AuthConnectResponse)
                    SendPacketRaw(connectRequest.Data);
            }

            FlushPackets();
        }

        private void PruneCachedPackets()
        {
            lastCachedPacketPruneTime = DateTime.UtcNow;

            var currentTime = (ushort)Timers.PortalYearTicks;

            // Make sure our comparison still works when ushort wraps every 18.2 hours.
            var removalList = cachedPackets.Values.Where(x => (currentTime >= x.Time ? currentTime : currentTime + ushort.MaxValue) - x.Time > cachedPacketRetentionTime);

            foreach (var packet in removalList)
                cachedPackets.TryRemove(packet.Sequence, out _);
        }

        // This is called from ConnectionListener.OnDataReceieve()->Session.ProcessPacket()->This
        /// <summary>
        /// Processes and incoming packet from a client.
        /// </summary>
        /// <param name="packet">The ClientPacket to process.</param>
        public void ProcessPacket(ClientPacket packet)
        {
            if (isReleased) // Session has been removed
                return;

            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("[{LoggingIdentifier}] Processing packet {Sequence}", session.LoggingIdentifier, packet.Header.Sequence);
            NetworkStatistics.C2S_Packets_Aggregate_Increment();

            if (!packet.VerifyCRC(ConnectionData.CryptoClient))
            {
                return;
            }

            // If the client sent a NAK then process it, whether the packet has a cleartext or an encrypted CRC
            if (packet.Header.HasFlag(PacketHeaderFlags.RequestRetransmit))
            {
                List<uint> uncached = null;

                foreach (uint sequence in packet.HeaderOptional.RetransmitData)
                {
                    if (!Retransmit(sequence))
                    {
                        if (uncached == null)
                            uncached = new List<uint>();

                        uncached.Add(sequence);
                    }
                }

                if (uncached != null)
                {
                    // Sends a response packet w/ PacketHeader.RejectRetransmit
                    var packetRejectRetransmit = new PacketRejectRetransmit(uncached);
                    EnqueueSend(packetRejectRetransmit);
                }

                NetworkStatistics.C2S_RequestsForRetransmit_Aggregate_Increment();

                // A cleartext crc NAK is never accompanied by additional data needed by the rest of the pipeline.
                // One in an encrypted packet rides with other headers or fragments, which still need processing.
                if (!packet.Header.HasFlag(PacketHeaderFlags.EncryptedChecksum))
                    return;
            }

            #region order-insensitive "half-processing"

            if (packet.Header.HasFlag(PacketHeaderFlags.Disconnect))
            {
                session.Terminate(SessionTerminationReason.PacketHeaderDisconnect);
                return;
            }

            if (packet.Header.HasFlag(PacketHeaderFlags.NetErrorDisconnect))
            {
                session.Terminate(SessionTerminationReason.ClientSentNetworkErrorDisconnect);
                return;
            }

            // depending on the current session state:
            // Set the next timeout tick value, to compare against in the WorldManager
            // Sessions that have gone past the AuthLoginRequest step will stay active for a longer period of time (exposed via configuration) 
            // Sessions that in the AuthLoginRequest will have a short timeout, as set in the AuthenticationHandler.DefaultAuthTimeout.
            // Example: Applications that check uptime will stay in the AuthLoginRequest state.
            session.Network.TimeoutTick = (session.State == SessionState.AuthLoginRequest) ?
                DateTime.UtcNow.AddSeconds(AuthenticationHandler.DefaultAuthTimeout).Ticks : // Default is 15s
                DateTime.UtcNow.AddSeconds(NetworkManager.DefaultSessionTimeout).Ticks; // Default is 60s

            #endregion

            #region Reordering stage

            // Reordering stage
            // Check if this packet's sequence is a sequence which we have already processed.
            // There are some exceptions:
            // Sequence 0 as we have several Seq 0 packets during connect.  This also cathes a case where it seems CICMDCommand arrives at any point with 0 sequence value too.
            // If the only header on the packet is AckSequence. It seems AckSequence can come in with the same sequence value sometimes.
            if (packet.Header.Sequence <= lastReceivedPacketSequence && packet.Header.Sequence != 0 &&
                !(packet.Header.Flags == PacketHeaderFlags.AckSequence && packet.Header.Sequence == lastReceivedPacketSequence))
            {
                packetLog.LogWarning("[{LoggingIdentifier}] Packet {Sequence} received again", session.LoggingIdentifier, packet.Header.Sequence);
                return;
            }

            // Check if this packet's sequence is greater then the next one we should be getting.
            // If true we must store it to replay once we have caught up.
            var desiredSeq = lastReceivedPacketSequence + 1;
            if (packet.Header.Sequence > desiredSeq)
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Packet {Sequence} received out of order", session.LoggingIdentifier, packet.Header.Sequence);

                // Hold only a packet that a retransmit request can reach.
                // DoRequestForRetransmission ends the session for one further ahead, but it runs at most once a second, and until then every such packet was held.
                var withinReach = packet.Header.Sequence - (desiredSeq + 1) <= CryptoSystem.MaximumEffortLevel;

                if (withinReach && !outOfOrderPackets.ContainsKey(packet.Header.Sequence))
                    outOfOrderPackets.TryAdd(packet.Header.Sequence, packet);

                if (desiredSeq + 2 <= packet.Header.Sequence && DateTime.UtcNow - LastRequestForRetransmitTime > new TimeSpan(0, 0, 1))
                    DoRequestForRetransmission(packet.Header.Sequence);

                return;
            }

            #endregion

            #region Final processing stage

            // Processing stage
            // If we reach here, this is a packet we should proceed with processing.
            HandleOrderedPacket(packet);
        
            // Process data now in sequence
            // Finally check if we have any out of order packets or fragments we need to process;
            CheckOutOfOrderPackets();
            CheckOutOfOrderFragments();

            #endregion
        }

        const uint MaxNumNakSeqIds = 115; //464 + header = 484;  (464 - 4) / 4

        /// <summary>
        /// request retransmission of lost sequences
        /// </summary>
        /// <param name="rcvdSeq">the sequence of the packet that was just received.</param>
        private void DoRequestForRetransmission(uint rcvdSeq)
        {
            var desiredSeq = lastReceivedPacketSequence + 1;
            List<uint> needSeq = new List<uint>();
            needSeq.Add(desiredSeq);
            uint bottom = desiredSeq + 1;
            if (rcvdSeq < bottom || rcvdSeq - bottom > CryptoSystem.MaximumEffortLevel)
            {
                session.Terminate(SessionTerminationReason.AbnormalSequenceReceived);
                return;
            }
            uint seqIdCount = 1;
            for (uint a = bottom; a < rcvdSeq; a++)
            {
                if (!outOfOrderPackets.ContainsKey(a))
                {
                    needSeq.Add(a);
                    seqIdCount++;
                    if (seqIdCount >= MaxNumNakSeqIds)
                    {
                        break;
                    }
                }
            }

            ServerPacket reqPacket = new ServerPacket();
            byte[] reqData = new byte[4 + (needSeq.Count * 4)];
            MemoryStream msReqData = new MemoryStream(reqData, 0, reqData.Length, true, true);
            msReqData.Write(BitConverter.GetBytes((uint)needSeq.Count), 0, 4);
            needSeq.ForEach(k => msReqData.Write(BitConverter.GetBytes(k), 0, 4));
            reqPacket.Data = msReqData;
            reqPacket.Header.Flags = PacketHeaderFlags.RequestRetransmit;

            EnqueueSend(reqPacket);

            LastRequestForRetransmitTime = DateTime.UtcNow;
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("[{LoggingIdentifier}] Requested retransmit of {Aggregate}", session.LoggingIdentifier, needSeq.Select(k => k.ToString()).Aggregate((a, b) => a + ", " + b));
            NetworkStatistics.S2C_RequestsForRetransmit_Aggregate_Increment();
        }

        private DateTime LastRequestForRetransmitTime = DateTime.MinValue;

        /// <summary>
        /// Handles a packet<para />
        /// Packets at this stage are already verified, "half processed", and reordered
        /// </summary>
        /// <param name="packet">ClientPacket to handle</param>
        private void HandleOrderedPacket(ClientPacket packet)
        {
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("[{LoggingIdentifier}] Handling packet {Sequence}", session.LoggingIdentifier, packet.Header.Sequence);

            // If we have an EchoRequest flag, we should flag to respond with an echo response on next send.
            if (packet.Header.HasFlag(PacketHeaderFlags.EchoRequest))
            {
                FlagEcho(packet.HeaderOptional.EchoRequestClientTime);
                VerifyEcho(packet.HeaderOptional.EchoRequestClientTime);
            }

            // If we have an AcknowledgeSequence flag, we can clear our cached packet buffer up to that sequence.
            if (packet.Header.HasFlag(PacketHeaderFlags.AckSequence))
                AcknowledgeSequence(packet.HeaderOptional.AckSequence);

            if (packet.Header.HasFlag(PacketHeaderFlags.TimeSync))
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Incoming TimeSync TS: {TimeSynch}", session.LoggingIdentifier, packet.HeaderOptional.TimeSynch);
                // Do something with this...
                // Based on network traces these are not 1:1.  Server seems to send them every 20 seconds per port.
                // Client seems to send them alternatingly every 2 or 4 seconds per port.
                // We will send this at a 20 second time interval.  I don't know what to do with these when we receive them at this point.
            }

            // This should be set on the first packet to the server indicating the client is logging in.
            // This is the start of a three-way handshake between the client and server (LoginRequest, ConnectRequest, ConnectResponse)
            // Note this would be sent to each server a client would connect too (Login and each world).
            // In our current implimenation we handle all roles in this one server.
            if (packet.Header.HasFlag(PacketHeaderFlags.LoginRequest))
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] LoginRequest", session.LoggingIdentifier);
                LoginRequestReceived = true;
                AuthenticationHandler.HandleLoginRequest(packet, session);
                return;
            }

            // Process all fragments out of the packet
            foreach (ClientPacketFragment fragment in packet.Fragments)
                ProcessFragment(fragment);

            // Update the last received sequence.
            if (packet.Header.Sequence != 0 && packet.Header.Flags != PacketHeaderFlags.AckSequence)
                lastReceivedPacketSequence = packet.Header.Sequence;
        }

        /// <summary>
        /// Processes a fragment, combining split fragments as needed, then handling them
        /// </summary>
        /// <param name="fragment">ClientPacketFragment to process</param>
        private void ProcessFragment(ClientPacketFragment fragment)
        {
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("[{LoggingIdentifier}] Processing fragment {Sequence}", session.LoggingIdentifier, fragment.Header.Sequence);

            // This message was handled already, or it is complete and waits for its turn. A message of 0 fragments would never be complete.
            if (fragment.Header.Sequence <= lastReceivedFragmentSequence || fragment.Header.Count == 0 || outOfOrderFragments.ContainsKey(fragment.Header.Sequence))
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Fragment {Sequence} is not needed, lastReceivedFragmentSequence = {LastReceivedFragmentSequence}", session.LoggingIdentifier, fragment.Header.Sequence, lastReceivedFragmentSequence);
                return;
            }

            ClientMessage message = null;

            // Check if this fragment is split
            if (fragment.Header.Count != 1)
            {
                // Packet is split
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Fragment {Sequence} is split, this index {Index} of {Count} fragments", session.LoggingIdentifier, fragment.Header.Sequence, fragment.Header.Index, fragment.Header.Count);

                if (partialFragments.TryGetValue(fragment.Header.Sequence, out var buffer))
                {
                    // Existing buffer, add this to it and check if we are finally complete.
                    if (!TryHoldFragments(1))
                        return;
                    if (!buffer.AddFragment(fragment))
                        Interlocked.Decrement(ref heldFragments);
                    if (packetLog.IsEnabled(LogLevel.Debug))
                        packetLog.LogDebug("[{LoggingIdentifier}] Added fragment {Sequence} to existing buffer. Buffer at {Count} of {TotalFragments}", session.LoggingIdentifier, fragment.Header.Sequence, buffer.Count, buffer.TotalFragments);
                    if (buffer.Complete)
                    {
                        // The buffer is complete, so we can go ahead and handle
                        if (packetLog.IsEnabled(LogLevel.Debug))
                            packetLog.LogDebug("[{LoggingIdentifier}] Buffer {Sequence} is complete", session.LoggingIdentifier, buffer.Sequence);
                        message = buffer.TryGetMessage();
                        if (partialFragments.TryRemove(fragment.Header.Sequence, out _))
                            Interlocked.Add(ref heldFragments, -buffer.Count);
                    }
                }
                else
                {
                    // No existing buffer, so add a new one for this fragment sequence.
                    if (!TryHoldFragments(1))
                        return;
                    if (packetLog.IsEnabled(LogLevel.Debug))
                        packetLog.LogDebug("[{LoggingIdentifier}] Creating new buffer {Sequence} for this split fragment", session.LoggingIdentifier, fragment.Header.Sequence);
                    var newBuffer = new MessageBuffer(fragment.Header.Sequence, fragment.Header.Count);
                    newBuffer.AddFragment(fragment);

                    if (packetLog.IsEnabled(LogLevel.Debug))
                        packetLog.LogDebug("[{LoggingIdentifier}] Added fragment {Sequence} to the new buffer. Buffer at {Count} of {TotalFragments}", session.LoggingIdentifier, fragment.Header.Sequence, newBuffer.Count, newBuffer.TotalFragments);
                    partialFragments.TryAdd(fragment.Header.Sequence, newBuffer);
                }
            }
            else
            {
                // Packet is not split, proceed with handling it.
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Fragment {Sequence} is not split", session.LoggingIdentifier, fragment.Header.Sequence);

                if (fragment.Data.Length >= 4) // ClientMessage must be a minimum of 4 bytes in length
                    message = new ClientMessage(fragment.Data);
            }

            // If message is not null, we have a complete message to handle
            if (message != null)
            {
                // First check if this message is the next sequence, if it is not, add it to our outOfOrderFragments
                if (fragment.Header.Sequence == lastReceivedFragmentSequence + 1)
                {
                    if (packetLog.IsEnabled(LogLevel.Debug))
                        packetLog.LogDebug("[{LoggingIdentifier}] Handling fragment {Sequence}", session.LoggingIdentifier, fragment.Header.Sequence);
                    HandleFragment(message);
                }
                else
                {
                    if (packetLog.IsEnabled(LogLevel.Debug))
                        packetLog.LogDebug("[{LoggingIdentifier}] Fragment {Sequence} is early, lastReceivedFragmentSequence = {LastReceivedFragmentSequence}", session.LoggingIdentifier, fragment.Header.Sequence, lastReceivedFragmentSequence);
                    if (TryHoldFragments(FragmentsHeldBy(message)))
                        outOfOrderFragments.TryAdd(fragment.Header.Sequence, message);
                }
            }
        }

        /// <summary>
        /// What a complete message counts as while it waits: the fragments its data would fill
        /// </summary>
        private static int FragmentsHeldBy(ClientMessage message)
        {
            return (int)((message.Data.Length + PacketFragment.MaxFragmentDataSize - 1) / PacketFragment.MaxFragmentDataSize);
        }

        /// <summary>
        /// Counts fragments that are about to be held. False when that would be more than MaxHeldFragments: they are not to be kept, and the session is terminated.
        /// </summary>
        private bool TryHoldFragments(int count)
        {
            if (Interlocked.Add(ref heldFragments, count) <= MaxHeldFragments)
                return true;

            Interlocked.Add(ref heldFragments, -count);

            // Terminate() starts the time a session is given to send its last packets, so it is called once
            if (session.PendingTermination == null)
                session.Terminate(SessionTerminationReason.AbnormalSequenceReceived, extraReason: $"more than {MaxHeldFragments} fragments held for messages that could not be handled yet");

            return false;
        }

        /// <summary>
        /// Handles a ClientMessage by calling using InboundMessageManager
        /// </summary>
        /// <param name="message">ClientMessage to process</param>
        private void HandleFragment(ClientMessage message)
        {
            InboundMessageManager.HandleClientMessage(message, session);
            lastReceivedFragmentSequence++;
        }

        /// <summary>
        /// Checks if we now have packets queued out of order which should be processed as the next sequence.
        /// </summary>
        private void CheckOutOfOrderPackets()
        {
            while (outOfOrderPackets.TryRemove(lastReceivedPacketSequence + 1, out var packet))
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Ready to handle out-of-order packet {Sequence}", session.LoggingIdentifier, packet.Header.Sequence);
                HandleOrderedPacket(packet);
            }
        }

        /// <summary>
        /// Checks if we now have fragments queued out of order which should be handled as the next sequence.
        /// </summary>
        private void CheckOutOfOrderFragments()
        {
            while (outOfOrderFragments.TryRemove(lastReceivedFragmentSequence + 1, out var message))
            {
                Interlocked.Add(ref heldFragments, -FragmentsHeldBy(message));

                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Ready to handle out of order fragment {ExpectedSequence}", session.LoggingIdentifier, lastReceivedFragmentSequence + 1);
                HandleFragment(message);
            }
        }

        //private List<EchoStamp> EchoStamps = new List<EchoStamp>();

        private static int EchoLogInterval = 5;
        private static int EchoInterval = 10;
        private static float EchoThreshold = 2.0f;
        private static float DiffThreshold = 0.01f;

        private float lastClientTime;
        private DateTime lastServerTime;

        private double lastDiff;
        private int echoDiff;

        private void VerifyEcho(float clientTime)
        {
            if (session.Player == null || session.logOffRequestTime != DateTime.MinValue)
                return;

            var serverTime = DateTime.UtcNow;

            if (lastClientTime == 0)
            {
                lastClientTime = clientTime;
                lastServerTime = serverTime;
                return;
            }

            var serverTimeDiff = serverTime - lastServerTime;
            var clientTimeDiff = clientTime - lastClientTime;

            var diff = Math.Abs(serverTimeDiff.TotalSeconds - clientTimeDiff);

            if (diff > EchoThreshold && diff - lastDiff > DiffThreshold)
            {
                lastDiff = diff;
                echoDiff++;

                if (echoDiff >= EchoLogInterval)
                    log.LogWarning("{Name} - TimeSync error: {EchoDiff} (diff: {Diff})", session.Player.Name, echoDiff, diff);

                if (echoDiff >= EchoInterval)
                {
                    log.LogError("{Name} - disconnected for speedhacking", session.Player.Name);

                    var actionChain = new ActionChain();
                    actionChain.AddAction(session.Player, () =>
                    {
                        //session.Network.EnqueueSend(new GameMessageBootAccount(session));
                        session.Network.EnqueueSend(new GameMessageSystemChat($"TimeSync: client speed error", ChatMessageType.Broadcast));
                        session.LogOffPlayer();

                        echoDiff = 0;
                        lastDiff = 0;
                        lastClientTime = 0;

                    });
                    actionChain.EnqueueChain();
                }
            }
            else if (echoDiff > 0)
            {
                if (echoDiff > EchoLogInterval)
                    log.LogWarning("{Name} - Diff: {Diff}", session.Player.Name, diff);

                lastDiff = 0;
                echoDiff = 0;
            }
        }

        //is this special channel
        private void FlagEcho(float clientTime)
        {
            var currentBundleLock = currentBundleLocks[(int)GameMessageGroup.InvalidQueue];
            lock (currentBundleLock)
            {
                var currentBundle = currentBundles[(int)GameMessageGroup.InvalidQueue];

                // Debug.Assert(clientTime == -1f, "Multiple EchoRequests before Flush, potential issue with network logic!");
                currentBundle.ClientTime = clientTime;
                currentBundle.ClientTimeReceived = Stopwatch.GetTimestamp();
                currentBundle.EncryptedChecksum = true;
            }
        }

        private void AcknowledgeSequence(uint sequence)
        {
            // TODO Sending Acks seems to cause some issues.  Needs further research.
            // if (!sendAck)
            //    sendAck = true;

            var removalList = cachedPackets.Keys.Where(x => x < sequence);

            foreach (var key in removalList)
                cachedPackets.TryRemove(key, out _);
        }

        private bool Retransmit(uint sequence)
        {
            if (cachedPackets.TryGetValue(sequence, out var cachedPacket))
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Retransmit {Sequence}", session.LoggingIdentifier, sequence);

                // The cached bytes stay as they were first sent. The flag, and the checksum that goes with it, are written into a copy.
                var length = cachedPacket.Data.Length;
                Span<byte> datagram = length <= packetBufferSize ? stackalloc byte[length] : new byte[length];

                cachedPacket.Data.CopyTo(datagram);
                cachedPacket.WriteHeader(datagram, cachedPacket.Flags | PacketHeaderFlags.Retransmission, ServerId, packetIteration);

                SendPacketRaw(datagram);

                return true;
            }

            if (packetLog.IsEnabled(LogLevel.Debug))
            {
                if (cachedPackets.Count > 0)
                {
                    // This is to catch a race condition between .Count and .Min() and .Max()
                    try
                    {
                        packetLog.LogDebug("Session {ClientId}\\{EndPointC2S} ({Account}:{Name}) retransmit requested packet {Sequence} not in cache. Cache range {Min} - {Max}.", session.Network?.ClientId, session.EndPointC2S, session.Account, session.Player?.Name, sequence, cachedPackets.Keys.Min(), cachedPackets.Keys.Max());
                    }
                    catch
                    {
                        packetLog.LogDebug("Session {ClientId}\\{EndPointC2S} ({Account}:{Name}) retransmit requested packet {Sequence} not in cache. Cache is empty. Race condition threw exception.", session.Network?.ClientId, session.EndPointC2S, session.Account, session.Player?.Name, sequence);
                    }
                }
                else
                    packetLog.LogDebug("Session {ClientId}\\{EndPointC2S} ({Account}:{Name}) retransmit requested packet {Sequence} not in cache. Cache is empty.", session.Network?.ClientId, session.EndPointC2S, session.Account, session.Player?.Name, sequence);
            }

            return false;
        }

        private const ushort packetIteration = 0x01;

        private void FlushPackets()
        {
            while (packetQueue.TryDequeue(out var packet))
            {
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Flushing packets, count {Count}", session.LoggingIdentifier, packetQueue.Count);

                if ((packet.Flags & PacketHeaderFlags.EncryptedChecksum) != 0 && ConnectionData.PacketSequence.CurrentValue == 0)
                    ConnectionData.PacketSequence = new Sequence.UIntSequence(1);

                bool isNak = (packet.Flags & PacketHeaderFlags.RequestRetransmit) != 0;
                bool isRejectRetransmit = (packet.Flags & PacketHeaderFlags.RejectRetransmit) != 0;

                // If we are only ACKing, then we don't seem to have to increment the sequence
                // The same goes for a NAK and for the reject of one: with a cleartext checksum they take no key,
                // and the client takes the next key with every new sequence number
                if (packet.Flags == PacketHeaderFlags.AckSequence || isNak || isRejectRetransmit)
                    packet.Sequence = ConnectionData.PacketSequence.CurrentValue;
                else
                    packet.Sequence = ConnectionData.PacketSequence.NextValue;
                packet.Time = (ushort)Timers.PortalYearTicks;

                FinishPacket(packet);

                // A request for retransmission can find the packet from here on. Its bytes are complete, and nothing writes to them again.
                if (packet.Sequence >= 2u && !isNak && !isRejectRetransmit)
                    cachedPackets.TryAdd(packet.Sequence, packet);

                SendPacket(packet);

                if (packet == connectRequest)
                    connectRequestSent = true;
            }
        }

        /// <summary>
        /// Completes the bytes of a packet for its first send: it takes its key, and its header is written
        /// </summary>
        private void FinishPacket(WirePacket packet)
        {
            packet.KeyedPayloadChecksum = packet.PayloadChecksum;

            if ((packet.Flags & PacketHeaderFlags.EncryptedChecksum) != 0)
            {
                uint issacXor = ConnectionData.IssacServer.Next();
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Setting Issac for packet {HashCode} to {IssacXor}", session.LoggingIdentifier, packet.GetHashCode(), issacXor);
                packet.KeyedPayloadChecksum ^= issacXor;
            }

            packet.WriteHeader(packet.Data, packet.Flags, ServerId, packetIteration);
        }

        private void SendPacket(WirePacket packet)
        {
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("[{LoggingIdentifier}] Sending packet {HashCode}", session.LoggingIdentifier, packet.GetHashCode());
            NetworkStatistics.S2C_Packets_Aggregate_Increment();

            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("{Packet}", packet);

            SendPacketRaw(packet.Data);
        }

        // Retransmits can overlap regular sends. Publish the address and its key together
        // and never modify a serialized address once another sender can see it.
        private sealed class Destination
        {
            private readonly IPAddress address;
            private readonly int port;
            public readonly SocketAddress Serialized;

            public Destination(IPEndPoint endpoint)
            {
                address = endpoint.Address;
                port = endpoint.Port;
                Serialized = endpoint.Serialize();
            }

            public bool Matches(IPEndPoint endpoint) => port == endpoint.Port && address.Equals(endpoint.Address);
        }

        private volatile Destination destination;

        private SocketAddress GetDestination(IPEndPoint endpoint)
        {
            var cached = destination;
            if (cached == null || !cached.Matches(endpoint))
                destination = cached = new Destination(endpoint);

            return cached.Serialized;
        }

        /// <summary>
        /// Sends the bytes of a finished packet: a first send, a retransmission, or the ConnectRequest again
        /// </summary>
        private void SendPacketRaw(ReadOnlySpan<byte> datagram)
        {
            // On connection to server, client expects response on the connection it initiated, once that occurs, the client connects to the +1 port and then the server transmits on that connection, while the client continues to transmit on the initial port.
            var outbound = session.EndPointS2C;
            var socket = (outbound is null) ? connectionC2S.Socket : connectionS2C.Socket;
            var endPoint = outbound ?? session.EndPointC2S;

            if (packetLog.IsEnabled(LogLevel.Debug))
            {
                var listenerEndpoint = (System.Net.IPEndPoint)socket.LocalEndPoint;
                var sb = new StringBuilder();
                sb.AppendLine(String.Format("[{5}] Sending Packet (Len: {0}) [{1}:{2}=>{3}:{4}]", datagram.Length, listenerEndpoint.Address, listenerEndpoint.Port, endPoint.Address, endPoint.Port, session.Network.ClientId));
                sb.AppendLine(datagram.ToArray().BuildPacketString());
                packetLog.LogDebug("{Sb}", sb);
            }

            try
            {
                socket.SendTo(datagram, SocketFlags.None, GetDestination(endPoint));
            }
            catch (SocketException ex)
            {
                // Unhandled Exception: System.Net.Sockets.SocketException: A message sent on a datagram socket was larger than the internal message buffer or some other network limit, or the buffer used to receive a datagram into was smaller than the datagram itself
                // at System.Net.Sockets.Socket.UpdateStatusAfterSocketErrorAndThrowException(SocketError error, String callerName)
                // at System.Net.Sockets.Socket.SendTo(Byte[] buffer, Int32 offset, Int32 size, SocketFlags socketFlags, EndPoint remoteEP)

                var listenerEndpoint = (System.Net.IPEndPoint)socket.LocalEndPoint;
                var sb = new StringBuilder();
                sb.AppendLine(ex.ToString());
                sb.AppendLine(String.Format("[{5}] Sending Packet (Len: {0}) [{1}:{2}=>{3}:{4}]", datagram.Length, listenerEndpoint.Address, listenerEndpoint.Port, endPoint.Address, endPoint.Port, session.Network.ClientId));
                log.LogError("{Message:l}", sb.ToString());

                session.Terminate(SessionTerminationReason.SendToSocketException, null, null, ex.Message);
            }
        }

        /// <summary>
        /// The most bytes SendBundle writes for one packet.<para />
        /// It adds the tail of a message of an exact multiple of MaxFragmentDataSize where there is no room for it (see FragmentCursor.TailSize),
        /// so a packet can pass MaxPacketSize by less than one fragment.
        /// </summary>
        private const int packetBufferSize = PacketHeader.HeaderSize + ServerPacket.MaxPacketSize + PacketFragment.MaxFragementSize;

        // What SendBundle works in belongs to the thread and not to the session:
        // Update can run on two threads for one session (NetworkManager.SendLoginRequestReject calls it from the receive thread).
        [ThreadStatic]
        private static List<FragmentCursor> bundleFragments;
        [ThreadStatic]
        private static byte[] packetBuffer;

        /// <summary>
        /// This function handles turning a bundle of messages (representing all messages accrued in a timeslice),
        /// into 1 or more packets, combining multiple messages into one packet or spliting large message across
        /// several packets as needed.
        /// </summary>
        /// <param name="bundle"></param>
        private void SendBundle(NetworkBundle bundle, GameMessageGroup group)
        {
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("[{LoggingIdentifier}] Sending Bundle", session.LoggingIdentifier);

            bool writeOptionalHeaders = true;

            var fragments = bundleFragments ??= new List<FragmentCursor>();
            var buffer = packetBuffer ??= new byte[packetBufferSize];

            fragments.Clear();

            // Pull all messages out and note where each one stands
            while (bundle.HasMoreMessages)
            {
                var message = bundle.Dequeue();

                fragments.Add(new FragmentCursor(message, ConnectionData.FragmentSequence++));
            }

            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("[{LoggingIdentifier}] Bundle Fragment Count: {Count}", session.LoggingIdentifier, fragments.Count);

            // Loop through while we have fragements
            while (fragments.Count > 0 || writeOptionalHeaders)
            {
                // The packet is written into the buffer, behind the place of its header. At the end it is copied to an array of its own size.
                PacketHeaderFlags flags = PacketHeaderFlags.None;
                int offset = PacketHeader.HeaderSize;
                uint payloadChecksum = 0u;

                if (fragments.Count > 0)
                    flags |= PacketHeaderFlags.BlobFragments;

                if (bundle.EncryptedChecksum)
                    flags |= PacketHeaderFlags.EncryptedChecksum;

                int availableSpace = ServerPacket.MaxPacketSize;

                // Pull first message and see if it is a large one
                if (fragments.Count > 0)
                {
                    var messages = CollectionsMarshal.AsSpan(fragments);
                    ref var firstMessage = ref messages[0];

                    // If a large message send only this one, filling the whole packet
                    if (firstMessage.DataRemaining >= availableSpace)
                    {
                        if (packetLog.IsEnabled(LogLevel.Debug))
                            packetLog.LogDebug("[{LoggingIdentifier}] Sending large fragment", session.LoggingIdentifier);
                        int size = firstMessage.WriteNextFragment(buffer.AsSpan(offset), ref payloadChecksum);
                        offset += size;
                        availableSpace -= size;
                        if (firstMessage.DataRemaining <= 0)
                            fragments.RemoveAt(0);
                    }
                    // Otherwise we'll write any optional headers and process any small messages that will fit
                    else
                    {
                        if (writeOptionalHeaders)
                        {
                            writeOptionalHeaders = false;
                            int size = WriteOptionalHeaders(bundle, buffer.AsSpan(offset), ref flags);
                            if (size > 0)
                            {
                                payloadChecksum += Hash32.Calculate(buffer.AsSpan(offset), size);
                                offset += size;
                                availableSpace -= size;
                            }
                        }

                        // The messages that still have data move to the front of the list, in their order. The others leave it.
                        int unfinished = 0;

                        for (int i = 0; i < messages.Length; i++)
                        {
                            ref var fragment = ref messages[i];
                            bool fragmentSkipped = false;

                            // Is this a large fragment and does it have a tail that needs sending?
                            if (!fragment.TailSent && availableSpace >= fragment.TailSize)
                            {
                                if (packetLog.IsEnabled(LogLevel.Debug))
                                    packetLog.LogDebug("[{LoggingIdentifier}] Sending tail fragment", session.LoggingIdentifier);
                                int size = fragment.WriteTailFragment(buffer.AsSpan(offset), ref payloadChecksum);
                                offset += size;
                                availableSpace -= size;
                            }
                            // Otherwise will this message fit in the remaining space?
                            else if (availableSpace >= fragment.NextSize)
                            {
                                if (packetLog.IsEnabled(LogLevel.Debug))
                                    packetLog.LogDebug("[{LoggingIdentifier}] Sending small message", session.LoggingIdentifier);
                                int size = fragment.WriteNextFragment(buffer.AsSpan(offset), ref payloadChecksum);
                                offset += size;
                                availableSpace -= size;
                            }
                            else
                                fragmentSkipped = true;

                            // If message is out of data, it is not kept
                            if (fragment.DataRemaining > 0)
                                messages[unfinished++] = fragment;

                            // UIQueue messages must go out in order. Otherwise, you might see an NPC's tells in an order that doesn't match their defined emotes.
                            if (fragmentSkipped && group == GameMessageGroup.UIQueue)
                            {
                                // The messages behind this one stay as they are
                                for (int j = i + 1; j < messages.Length; j++)
                                    messages[unfinished++] = messages[j];

                                break;
                            }
                        }

                        // Remove all completed messages
                        fragments.RemoveRange(unfinished, fragments.Count - unfinished);
                    }
                }
                // If no messages, write optional headers
                else
                {
                    if (packetLog.IsEnabled(LogLevel.Debug))
                        packetLog.LogDebug("[{LoggingIdentifier}] No messages, just sending optional headers", session.LoggingIdentifier);
                    if (writeOptionalHeaders)
                    {
                        writeOptionalHeaders = false;
                        int size = WriteOptionalHeaders(bundle, buffer.AsSpan(offset), ref flags);
                        if (size > 0)
                        {
                            payloadChecksum += Hash32.Calculate(buffer.AsSpan(offset), size);
                            offset += size;
                            availableSpace -= size;
                        }
                    }
                }

                if (!isReleased) // Session has been removed
                    packetQueue.Enqueue(new WirePacket(buffer.AsSpan(0, offset).ToArray(), flags, payloadChecksum));
            }
        }

        /// <summary>
        /// Writes the bundle's optional headers to the start of buffer, and adds their flags to flags
        /// </summary>
        /// <returns>The number of bytes written</returns>
        private int WriteOptionalHeaders(NetworkBundle bundle, Span<byte> buffer, ref PacketHeaderFlags flags)
        {
            int size = 0;

            if (bundle.SendAck) // 0x4000
            {
                flags |= PacketHeaderFlags.AckSequence;
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Outgoing AckSeq: {LastReceivedPacketSequence}", session.LoggingIdentifier, lastReceivedPacketSequence);
                BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(size), lastReceivedPacketSequence);
                size += sizeof(uint);
            }

            if (bundle.TimeSync) // 0x1000000
            {
                flags |= PacketHeaderFlags.TimeSync;
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Outgoing TimeSync TS: {PortalYearTicks}", session.LoggingIdentifier, Timers.PortalYearTicks);
                BinaryPrimitives.WriteDoubleLittleEndian(buffer.Slice(size), Timers.PortalYearTicks);
                size += sizeof(double);
            }

            if (bundle.ClientTime != -1f) // 0x4000000
            {
                flags |= PacketHeaderFlags.EchoResponse;
                if (packetLog.IsEnabled(LogLevel.Debug))
                    packetLog.LogDebug("[{LoggingIdentifier}] Outgoing EchoResponse: {ClientTime}", session.LoggingIdentifier, bundle.ClientTime);
                BinaryPrimitives.WriteSingleLittleEndian(buffer.Slice(size), bundle.ClientTime);
                // The holding time: the seconds between the EchoRequest's arrival and this reply.
                // The client takes its round trip as (its time now) - (the echoed time) - (the holding time).
                BinaryPrimitives.WriteSingleLittleEndian(buffer.Slice(size + sizeof(float)), (float)Stopwatch.GetElapsedTime(bundle.ClientTimeReceived).TotalSeconds);
                size += 2 * sizeof(float);
            }

            return size;
        }


        private bool isReleased;

        /// <summary>
        /// This will empty out arrays, collections and dictionaries, and mark the object as released.
        /// Any further work assigned to this object will be ignored.
        /// </summary>
        public void ReleaseResources()
        {
            isReleased = true;

            for (int i = 0; i < currentBundles.Length; i++)
            {
                currentBundles[i] = null;
                spareBundles[i] = null;
            }

            outOfOrderPackets.Clear();
            partialFragments.Clear();
            outOfOrderFragments.Clear();

            cachedPackets.Clear();

            packetQueue.Clear();

            ConnectionData.CryptoClient.ReleaseResources();
        }
    }
}
