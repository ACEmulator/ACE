using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// Runs whole retail sessions, both directions, through the reader, the writer, the bookkeeping of sequences and keys, and the assembly of messages.<para />
    /// The connect request carries both seeds in the clear, so every checksum in a capture can be checked.<para />
    /// The captures aren't in the repository. They are looked for in a "resources" folder beside it, and the tests are inconclusive without them.
    /// </summary>
    [TestClass]
    public class RetailCaptureTests
    {
        private sealed class Connection
        {
            public KeyStream ServerKeys;
            public KeyStream ClientKeys;

            public InboundSequenceTracker FromServer;
            public InboundSequenceTracker FromClient;

            public readonly FragmentAssembler ServerMessages = new FragmentAssembler(ushort.MaxValue, int.MaxValue);
            public readonly FragmentAssembler ClientMessages = new FragmentAssembler(ushort.MaxValue, int.MaxValue);

            public uint LastClientMessage;
            public uint LastServerMessage;
        }

        [TestMethod]
        [DataRow("02-01-2017/Asherons-Call-1/pkt_2017-1-29_1485716588_log.pcap")]
        [DataRow("02-01-2017/Asherons-Call-5/pkt_2017-1-31_1485861182_log.pcap")]
        [DataRow("02-01-2017/baron-of-colier-random-last-day/pkt_2017-1-30_1485816047_log.pcap")]
        public void EveryPacket_ParsesVerifiesAndIsWrittenAgainAsItWas(string capture)
        {
            var path = FindCapture(capture);

            if (path == null)
                Assert.Inconclusive($"Capture not found: {capture}");

            // Keyed by the server's main port. Its second port is the next one up.
            var connections = new Dictionary<int, Connection>();

            var packets = 0;
            var encrypted = 0;
            var retransmissions = 0;
            var secondCopies = 0;
            var messages = 0;
            var largestMessage = 0;
            var ignoredFragments = 0;
            var clientMessages = new HashSet<uint>();
            var clientMessagesTwice = 0;
            var clientMessagesNotNext = 0;
            var clientQueues = new SortedSet<int>();
            var loginRequests = 0;
            var serverQueues = new SortedSet<int>();
            var serverIds = new SortedSet<string>();
            var serverPacketsWithFragments = 0;
            var serverPacketsMixingQueues = 0;
            var serverMessages = 0;
            var serverMessagesNotAscending = 0;
            var serverSequencedWithoutFragments = 0;
            var fragments = 0;
            var largestPayload = 0;
            var flagsSeen = PacketHeaderFlags.None;

            foreach (var datagram in PcapReader.Read(path))
            {
                var fromServer = IsServerPort(datagram.SourcePort);

                if (fromServer == IsServerPort(datagram.DestinationPort))
                    continue;

                packets++;

                var where = $"Packet {packets}";

                Assert.IsTrue(InboundPacket.TryParse(datagram.Payload, out var packet), $"{where} doesn't parse.");

                flagsSeen |= packet.Flags;
                largestPayload = Math.Max(largestPayload, packet.Size);

                foreach (var fragment in packet.GetFragments())
                {
                    fragments++;

                    Assert.IsLessThan(fragment.Count, fragment.Index, where);
                }

                if (packet.Has(PacketHeaderFlags.Retransmission))
                    retransmissions++;

                Assert.IsTrue(PacketRebuilder.CanRebuild(packet), $"{where}, of {packet.Size} bytes with the flags {packet.Flags}, can't be written again.");
                Assert.AreEqual(Convert.ToHexStringLower(datagram.Payload), Convert.ToHexStringLower(PacketRebuilder.Rebuild(packet)), where);

                var port = (fromServer ? datagram.SourcePort : datagram.DestinationPort) & ~1;

                if (packet.Has(PacketHeaderFlags.ConnectRequest))
                {
                    var connectRequest = ConnectRequestHeader.Read(packet.ConnectRequest);

                    connections[port] = new Connection
                    {
                        ServerKeys = new KeyStream(connectRequest.ServerSeed),
                        ClientKeys = new KeyStream(connectRequest.ClientSeed),
                        FromServer = new InboundSequenceTracker(connectRequest.ServerSeed, InboundSequenceTracker.RetailMaxSequenceGap, InboundSequenceTracker.RetailMaxMissing),
                        FromClient = new InboundSequenceTracker(connectRequest.ClientSeed, InboundSequenceTracker.RetailMaxSequenceGap, InboundSequenceTracker.RetailMaxMissing),
                    };
                }

                if (packet.Has(PacketHeaderFlags.LoginRequest))
                {
                    // What it carries is an account's, so none of it is written out
                    Assert.IsTrue(LoginRequestHeader.TryParse(packet.LoginRequest, out var loginRequest), $"{where} has a login request that can't be read.");
                    Assert.IsTrue(loginRequest.ClientVersion.SequenceEqual("1802"u8), where);
                    Assert.AreEqual(NetAuthType.GlsTicket, loginRequest.AuthType, where);
                    Assert.IsGreaterThan(0, loginRequest.Account.Length, where);
                    Assert.IsGreaterThan(0, loginRequest.Secret.Length, where);
                    Assert.AreEqual(0, loginRequest.AccountToLoginAs.Length, where);

                    loginRequests++;
                }

                connections.TryGetValue(port, out var connection);

                var tracker = fromServer ? connection?.FromServer : connection?.FromClient;

                if (!packet.Has(PacketHeaderFlags.EncryptedChecksum))
                {
                    Assert.IsTrue(packet.IsPlainChecksumValid, $"{where} has a bad plain checksum.");
                    Assert.IsFalse(packet.Has(PacketHeaderFlags.BlobFragments), $"{where} has fragments and a plain checksum.");

                    if (packet.Sequence != 0)
                    {
                        Assert.IsNotNull(tracker, $"{where} has a sequence, but no connection has been set up on port {port}.");

                        tracker.Accept(packet.Sequence, encrypted: false);
                    }

                    continue;
                }

                encrypted++;

                Assert.IsNotNull(tracker, $"{where} has an encrypted checksum, but no connection has been set up on port {port}.");
                Assert.IsGreaterThanOrEqualTo(2u, packet.Sequence, where);

                var keys = fromServer ? connection.ServerKeys : connection.ClientKeys;

                Assert.AreEqual(keys[packet.Sequence], packet.ChecksumKey, $"{where}, sequence {packet.Sequence}, doesn't match its key.");

                // The tracker knows the key of every packet that has not arrived yet, and of no other
                if (tracker.TryPeekKey(packet.Sequence, out var key))
                {
                    Assert.AreEqual(packet.ChecksumKey, key, $"{where}, sequence {packet.Sequence}, doesn't match the tracker's key.");

                    tracker.Accept(packet.Sequence, encrypted: true);

                    // A packet's fragments count once, so a second copy of it is left out
                    var assembler = fromServer ? connection.ServerMessages : connection.ClientMessages;

                    if (fromServer)
                    {
                        var firstQueue = -1;
                        var mixed = false;

                        foreach (var fragment in packet.GetFragments())
                        {
                            if (firstQueue == -1)
                                firstQueue = fragment.Queue;
                            else if (fragment.Queue != firstQueue)
                                mixed = true;

                            serverQueues.Add(fragment.Queue);
                            serverIds.Add((fragment.Id >> 24).ToString("X2"));
                        }

                        if (firstQueue == -1)
                            serverSequencedWithoutFragments++;
                        else
                            serverPacketsWithFragments++;

                        if (mixed)
                            serverPacketsMixingQueues++;
                    }

                    foreach (var fragment in packet.GetFragments())
                    {
                        var result = assembler.Add(fragment, out var message);

                        if (result == FragmentResult.Ignored)
                            ignoredFragments++;

                        if (result != FragmentResult.Complete)
                            continue;

                        messages++;
                        largestMessage = Math.Max(largestMessage, message.Length);

                        if (fromServer)
                        {
                            serverMessages++;

                            if (!WireFormat.IsNewer(fragment.Sequence, connection.LastServerMessage))
                                serverMessagesNotAscending++;

                            connection.LastServerMessage = fragment.Sequence;
                        }
                        else
                        {
                            if (!clientMessages.Add(fragment.Sequence))
                                clientMessagesTwice++;

                            clientQueues.Add(fragment.Queue);

                            if (fragment.Sequence != connection.LastClientMessage + 1)
                                clientMessagesNotNext++;

                            connection.LastClientMessage = fragment.Sequence;
                        }

                        // Every message starts with its opcode
                        Assert.IsGreaterThanOrEqualTo(4, message.Length, where);
                    }
                }
                else
                    secondCopies++;
            }

            var stillMissing = 0;
            var stillPartial = 0;

            foreach (var connection in connections.Values)
            {
                stillMissing += connection.FromServer.MissingCount + connection.FromClient.MissingCount;
                stillPartial += connection.ServerMessages.PartialCount + connection.ClientMessages.PartialCount;
            }

            Console.WriteLine($"{capture}: {packets} packets, {connections.Count} connections, {encrypted} with an encrypted checksum, " +
                $"{retransmissions} retransmissions, {fragments} fragments, largest payload {largestPayload}");
            Console.WriteLine($"  tracker: {secondCopies} second copies, {stillMissing} sequences still missing at the end");
            Console.WriteLine($"  assembler: {messages} messages, the largest of {largestMessage} bytes, {ignoredFragments} fragments ignored, {stillPartial} messages still partial at the end");

            var clientNumbersMissing = 0;

            for (var sequence = 1u; sequence <= clientMessages.Max(); sequence++)
            {
                if (!clientMessages.Contains(sequence))
                    clientNumbersMissing++;
            }

            Console.WriteLine($"  client messages: {clientMessages.Count} numbered {clientMessages.Min()} to {clientMessages.Max()}, {clientNumbersMissing} numbers not seen, {clientMessagesTwice} seen twice, " +
                $"{clientMessagesNotNext} not the number after the one before on the same connection, queues {string.Join(" ", clientQueues)}");

            Console.WriteLine($"  server: {serverPacketsWithFragments} packets with fragments, {serverPacketsMixingQueues} of them with more than one queue, {serverSequencedWithoutFragments} sequenced without fragments, " +
                $"{serverMessages} messages, {serverMessagesNotAscending} completed after a later-numbered one, queues {string.Join(" ", serverQueues)}, id top bytes {string.Join(" ", serverIds)}");

            Assert.IsGreaterThan(0, loginRequests);

            // One counter numbers all of a client's messages, to whichever server they go.
            // So a retail server does not see every number, and only a server that is a client's only one can wait for the next.
            Assert.AreEqual(0, clientNumbersMissing);
            Assert.AreEqual(0, clientMessagesTwice);

            Assert.IsGreaterThan(1000, messages);
            Assert.AreEqual(0, ignoredFragments);
            Console.WriteLine($"  flags seen: {flagsSeen}");

            Assert.IsGreaterThan(1000, packets);
            Assert.IsGreaterThan(1000, encrypted);
            Assert.IsGreaterThan(1000, fragments);
            Assert.IsLessThanOrEqualTo(WireFormat.MaxPayloadSize, largestPayload);
        }

        private static bool IsServerPort(ushort port)
        {
            return port >= 9000 && port <= 9100;
        }

        private static string FindCapture(string relativePath)
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "resources", "Logs Unpacked", relativePath);

                if (File.Exists(path))
                    return path;
            }

            return null;
        }
    }
}
