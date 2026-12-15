using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Packets;
using ACE.Networking.Tests.Packets;

namespace ACE.Networking.Tests.Server
{
    internal delegate void BuildPacket(ref PacketWriter writer);

    /// <summary>
    /// A client for the tests: it builds the packets of a client, and reads a server's packets as a client has to.
    /// With <see cref="Tick"/> it also acknowledges, asks for what is missing, and sends again what it is asked for.
    /// </summary>
    internal sealed class TestClient
    {
        private const double AckInterval = 2.0;
        private const double RetransmitRequestInterval = 0.6;

        private readonly byte[] buffer = new byte[WireFormat.MaxDatagramSize];
        private readonly FragmentAssembler assembler = new FragmentAssembler(ushort.MaxValue, int.MaxValue);

        private KeyStream keys;
        private double lastAckTime;

        public ConnectRequestHeader ConnectRequest;
        public ushort ServerId;
        public InboundSequenceTracker FromServer;

        /// <summary>
        /// The server's messages as they were completed: number, queue, bytes
        /// </summary>
        public readonly List<(uint Sequence, ushort Queue, byte[] Message)> Messages = new List<(uint, ushort, byte[])>();

        /// <summary>
        /// The packets with a sequence of their own that the server has not acknowledged
        /// </summary>
        public readonly Dictionary<uint, byte[]> Sent = new Dictionary<uint, byte[]>();

        /// <summary>
        /// What this client wants to send without being asked: answers to the server's requests for retransmission
        /// </summary>
        public readonly List<byte[]> Outbox = new List<byte[]>();

        public readonly List<uint> AcksReceived = new List<uint>();
        public readonly List<uint> RequestedByServer = new List<uint>();
        public readonly List<uint> RejectedByServer = new List<uint>();
        public readonly List<double> TimeSyncs = new List<double>();
        public readonly List<(float RequestTime, float HoldingTime)> EchoResponses = new List<(float, float)>();

        public uint HighestSequenceSent = 1;
        public uint NextMessageSequence = 1;

        public int ConnectRequests;
        public int PacketsWithOwnSequence;
        public int PlainPackets;
        public int Retransmissions;
        public int Duplicates;
        public int LargestPayload;

        public byte[] LoginRequest(string account, string password)
        {
            var body = new byte[WireFormat.MaxPayloadSize];
            var length = LoginRequestHeader.Write(body, "1802"u8, Encoding.ASCII.GetBytes(account), Encoding.ASCII.GetBytes(password), timestamp: 1485716588);

            var writer = new PacketWriter(buffer);

            writer.WriteLoginRequest(body.AsSpan(0, length));

            return buffer.AsSpan(0, writer.Finish(sequence: 0, id: 0, time: 0, iteration: 0)).ToArray();
        }

        public byte[] ConnectResponse(ulong cookie)
        {
            var writer = new PacketWriter(buffer);

            writer.WriteConnectResponse(cookie);

            return buffer.AsSpan(0, writer.Finish(sequence: 0, id: 0, time: 0, iteration: 0)).ToArray();
        }

        /// <summary>
        /// A packet with the next sequence and its key.
        /// </summary>
        public byte[] Sequenced(BuildPacket build)
        {
            var writer = new PacketWriter(buffer);

            build(ref writer);

            var sequence = ++HighestSequenceSent;
            var datagram = buffer.AsSpan(0, writer.Finish(sequence, (ushort)ConnectRequest.NetId, time: 7, iteration: 1, keys[sequence])).ToArray();

            Sent.Add(sequence, datagram);

            return datagram;
        }

        /// <summary>
        /// A packet with a plain checksum, which repeats the last sequence used.
        /// </summary>
        public byte[] Plain(BuildPacket build)
        {
            var writer = new PacketWriter(buffer);

            build(ref writer);

            return buffer.AsSpan(0, writer.Finish(HighestSequenceSent, (ushort)ConnectRequest.NetId, time: 7, iteration: 1)).ToArray();
        }

        /// <summary>
        /// One packet with whole messages, numbered as a client numbers them.
        /// </summary>
        public byte[] MessagePacket(params byte[][] messages)
        {
            return Sequenced((ref PacketWriter writer) =>
            {
                foreach (var message in messages)
                    writer.WriteFragment(NextMessageSequence++, 0x03000000, count: 1, index: 0, queue: 3, message);
            });
        }

        /// <summary>
        /// A message of any length, one fragment to a packet.
        /// </summary>
        public List<byte[]> MessagePackets(byte[] message)
        {
            var sequence = NextMessageSequence++;
            var count = (message.Length + WireFormat.MaxFragmentDataSize - 1) / WireFormat.MaxFragmentDataSize;
            var packets = new List<byte[]>();

            for (var index = 0; index < count; index++)
            {
                var start = index * WireFormat.MaxFragmentDataSize;
                var data = message.AsMemory(start, Math.Min(WireFormat.MaxFragmentDataSize, message.Length - start));
                var fragmentIndex = (ushort)index;

                packets.Add(Sequenced((ref PacketWriter writer) => writer.WriteFragment(sequence, 0x03000000, (ushort)count, fragmentIndex, queue: 3, data.Span)));
            }

            return packets;
        }

        /// <summary>
        /// Takes a datagram from the server. Whatever the server sends has to be well formed.
        /// </summary>
        public void Handle(byte[] datagram)
        {
            Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet), "The server sent a packet that can't be read.");

            LargestPayload = Math.Max(LargestPayload, packet.Size);

            var encrypted = packet.Has(PacketHeaderFlags.EncryptedChecksum);

            if (packet.Has(PacketHeaderFlags.ConnectRequest))
            {
                Assert.IsTrue(packet.IsPlainChecksumValid);
                Assert.AreEqual(0u, packet.Sequence);

                ConnectRequests++;

                if (FromServer != null)
                    return;

                ConnectRequest = ConnectRequestHeader.Read(packet.ConnectRequest);
                ServerId = packet.Id;

                keys = new KeyStream(ConnectRequest.ClientSeed);
                FromServer = new InboundSequenceTracker(ConnectRequest.ServerSeed, InboundSequenceTracker.RetailMaxSequenceGap, InboundSequenceTracker.RetailMaxMissing);

                return;
            }

            Assert.IsNotNull(FromServer, "The server sent a packet before its connect request.");
            Assert.AreEqual(ServerId, packet.Id);

            if (encrypted)
            {
                Assert.IsGreaterThanOrEqualTo(2u, packet.Sequence);

                if (!FromServer.TryPeekKey(packet.Sequence, out var key))
                {
                    Duplicates++;

                    return;
                }

                Assert.AreEqual(key, packet.ChecksumKey, $"The server's packet {packet.Sequence} doesn't match its key.");

                PacketsWithOwnSequence++;
            }
            else
            {
                Assert.IsTrue(packet.IsPlainChecksumValid, "The server sent a packet with a bad plain checksum.");
                Assert.IsFalse(packet.Has(PacketHeaderFlags.BlobFragments), "The server sent messages under a plain checksum.");

                PlainPackets++;
            }

            if (packet.Has(PacketHeaderFlags.Retransmission))
                Retransmissions++;

            FromServer.Accept(packet.Sequence, encrypted);

            if (packet.Has(PacketHeaderFlags.AckSequence))
            {
                AcksReceived.Add(packet.AckSequence);

                // retail: the packet with the acknowledged sequence itself is kept
                foreach (var sequence in new List<uint>(Sent.Keys))
                {
                    if (WireFormat.IsNewer(packet.AckSequence, sequence))
                        Sent.Remove(sequence);
                }
            }

            if (packet.Has(PacketHeaderFlags.RequestRetransmit))
            {
                var rejected = new List<uint>();

                for (var i = 0; i < packet.RetransmitRequest.Count; i++)
                {
                    var sequence = packet.RetransmitRequest[i];

                    RequestedByServer.Add(sequence);

                    if (Sent.TryGetValue(sequence, out var kept))
                    {
                        var again = (byte[])kept.Clone();

                        PacketWriter.SetRetransmission(again);
                        Outbox.Add(again);
                    }
                    else
                        rejected.Add(sequence);
                }

                if (rejected.Count > 0)
                    Outbox.Add(Plain((ref PacketWriter writer) => writer.WriteRetransmitReject(rejected.ToArray())));
            }

            if (packet.Has(PacketHeaderFlags.RejectRetransmit))
            {
                for (var i = 0; i < packet.RetransmitReject.Count; i++)
                {
                    RejectedByServer.Add(packet.RetransmitReject[i]);
                    FromServer.Forget(packet.RetransmitReject[i]);
                }
            }

            if (packet.Has(PacketHeaderFlags.TimeSync))
                TimeSyncs.Add(packet.TimeSync);

            if (packet.Has(PacketHeaderFlags.EchoResponse))
                EchoResponses.Add((packet.EchoResponseTime, packet.EchoResponseHoldingTime));

            foreach (var fragment in packet.GetFragments())
            {
                var result = assembler.Add(fragment, out var message);

                Assert.AreNotEqual(FragmentResult.Ignored, result, "The server sent a fragment that doesn't fit its message.");

                if (result == FragmentResult.Complete)
                    Messages.Add((fragment.Sequence, fragment.Queue, message.ToArray()));
            }
        }

        /// <summary>
        /// What a client sends by the clock: a request for the server's packets that are missing, or else an acknowledgement.
        /// </summary>
        public byte[] Tick(double now)
        {
            if (FromServer.MissingCount > 0)
            {
                if (now - lastAckTime < RetransmitRequestInterval)
                    return null;

                lastAckTime = now;

                var missing = new uint[Math.Min(FromServer.MissingCount, 114)];

                FromServer.CopyMissing(missing);

                return Plain((ref PacketWriter writer) => writer.WriteRetransmitRequest(missing));
            }

            if (now - lastAckTime < AckInterval)
                return null;

            lastAckTime = now;

            var highest = FromServer.Highest;

            return Plain((ref PacketWriter writer) => writer.WriteAck(highest));
        }
    }
}
