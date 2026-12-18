using System;
using System.Buffers.Binary;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// Packets from the start of a real retail session, in the order they crossed the wire. None of them carries account or character data.<para />
    /// Source: the capture pkt_2017-1-29_1485716588_log.pcap, packets 2, 3, 8, 9, 10, 11 and 13.
    /// </summary>
    [TestClass]
    public class RetailPacketTests
    {
        // Server to client
        private const string ConnectRequest = "0000000000000400b951a9d50b00000020000200f1c8d777c3f3bf416d3c8e580b54da4b50000000ba820d54af5ca734ccb3dc33";
        private const string ServerSequence3 = "0300000006000000089d7f4f0b000300140002000700000008000b030100140000000500eaf70000";
        private const string ServerSequence4 = "040000000240000896f870e00b0005000a00020003000000780000000100";
        private const string ServerSequence5 = "050000000240000c683b2c130b000900120002000400000070ed8f409217823f2e0000000400";

        // Client to server
        private const string ConnectResponse = "0000000000000800ad016c5f50000000080002006d3c8e580b54da4b";
        private const string ClientSequence3 = "0300000006000008edca082b500004001a000200d0010000020002000000020000230100140000000500eaf70000";
        private const string ClientSequence4 = "040000000240000bbf0e981d50000700160002000400000076bbb07ac3f3bf4170ed8f40280000000300";

        private const ulong Cookie = 0x4BDA540B588E3C6D;
        private const uint ServerSeed = 0x540D82BA;
        private const uint ClientSeed = 0x34A75CAF;
        private const ushort ServerId = 11;
        private const ushort ClientId = 80;
        private const ushort Iteration = 2;

        private const ushort DatabaseQueue = 5;

        private static readonly byte[] FragmentData = { 0xEA, 0xF7, 0x00, 0x00 };

        [TestMethod]
        public void ConnectRequest_Reads()
        {
            Assert.IsTrue(InboundPacket.TryParse(Convert.FromHexString(ConnectRequest), out var packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);

            Assert.AreEqual(PacketHeaderFlags.ConnectRequest, packet.Flags);
            Assert.AreEqual(0u, packet.Sequence);
            Assert.AreEqual(ServerId, packet.Id);
            Assert.AreEqual(Iteration, packet.Iteration);

            var request = packet.ConnectRequest;

            Assert.AreEqual(WireFormat.ConnectRequestSize, request.Length);
            Assert.AreEqual(536068983.843, BinaryPrimitives.ReadDoubleLittleEndian(request), 0.001);
            Assert.AreEqual(Cookie, BinaryPrimitives.ReadUInt64LittleEndian(request.Slice(8)));
            Assert.AreEqual((uint)ClientId, BinaryPrimitives.ReadUInt32LittleEndian(request.Slice(16)));
            Assert.AreEqual(ServerSeed, BinaryPrimitives.ReadUInt32LittleEndian(request.Slice(20)));
            Assert.AreEqual(ClientSeed, BinaryPrimitives.ReadUInt32LittleEndian(request.Slice(24)));
        }

        [TestMethod]
        public void ConnectResponse_Reads()
        {
            Assert.IsTrue(InboundPacket.TryParse(Convert.FromHexString(ConnectResponse), out var packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);

            Assert.AreEqual(PacketHeaderFlags.ConnectResponse, packet.Flags);
            Assert.AreEqual(ClientId, packet.Id);
            Assert.AreEqual(Cookie, packet.ConnectResponse);
        }

        [TestMethod]
        public void ServerPacket_WithFragment_Reads()
        {
            Assert.IsTrue(InboundPacket.TryParse(Convert.FromHexString(ServerSequence3), out var packet));

            Assert.AreEqual(PacketHeaderFlags.EncryptedChecksum | PacketHeaderFlags.BlobFragments, packet.Flags);
            Assert.AreEqual(3u, packet.Sequence);
            Assert.AreEqual((ushort)3, packet.Time);
            Assert.AreEqual((ushort)20, packet.Size);

            var count = 0;

            foreach (var fragment in packet.GetFragments())
            {
                count++;

                Assert.AreEqual(7u, fragment.Sequence);
                Assert.AreEqual(0x030B0008u, fragment.Id);
                Assert.AreEqual((ushort)1, fragment.Count);
                Assert.AreEqual((ushort)0, fragment.Index);
                Assert.AreEqual(DatabaseQueue, fragment.Queue);
                CollectionAssert.AreEqual(FragmentData, fragment.Data.ToArray());
            }

            Assert.AreEqual(1, count);
        }

        [TestMethod]
        public void ServerPacket_WithEchoResponse_Reads()
        {
            Assert.IsTrue(InboundPacket.TryParse(Convert.FromHexString(ServerSequence5), out var packet));

            Assert.AreEqual(PacketHeaderFlags.EncryptedChecksum | PacketHeaderFlags.AckSequence | PacketHeaderFlags.EchoResponse | PacketHeaderFlags.Flow, packet.Flags);
            Assert.AreEqual(4u, packet.AckSequence);
            Assert.AreEqual(4.498f, packet.EchoResponseTime, 0.001f);
            Assert.AreEqual(1.016f, packet.EchoResponseHoldingTime, 0.001f);
            Assert.AreEqual(46u, packet.FlowBytes);
            Assert.AreEqual((ushort)4, packet.FlowInterval);
        }

        [TestMethod]
        public void ClientPacket_WithTimeSyncAndEchoRequest_Reads()
        {
            Assert.IsTrue(InboundPacket.TryParse(Convert.FromHexString(ClientSequence4), out var packet));

            Assert.AreEqual(PacketHeaderFlags.EncryptedChecksum | PacketHeaderFlags.AckSequence | PacketHeaderFlags.TimeSync | PacketHeaderFlags.EchoRequest | PacketHeaderFlags.Flow, packet.Flags);
            Assert.AreEqual(4u, packet.AckSequence);
            Assert.AreEqual(536068986.690, packet.TimeSync, 0.001);
            Assert.AreEqual(4.498f, packet.EchoRequestTime, 0.001f);
            Assert.AreEqual(40u, packet.FlowBytes);
            Assert.AreEqual((ushort)3, packet.FlowInterval);
        }

        [TestMethod]
        public void SequencedPackets_HaveTheKeysOfTheirSeeds()
        {
            var serverKeys = new KeyStream(ServerSeed);

            AssertKey(serverKeys, ServerSequence3);
            AssertKey(serverKeys, ServerSequence4);
            AssertKey(serverKeys, ServerSequence5);

            // The client's keys come from the seed that the connect request calls "incoming"
            var clientKeys = new KeyStream(ClientSeed);

            AssertKey(clientKeys, ClientSequence3);
            AssertKey(clientKeys, ClientSequence4);
        }

        [TestMethod]
        [DataRow(ConnectRequest)]
        [DataRow(ServerSequence3)]
        [DataRow(ServerSequence4)]
        [DataRow(ServerSequence5)]
        [DataRow(ConnectResponse)]
        [DataRow(ClientSequence3)]
        [DataRow(ClientSequence4)]
        public void EveryPacket_IsWrittenAgainFromWhatWasRead(string datagram)
        {
            Assert.IsTrue(InboundPacket.TryParse(Convert.FromHexString(datagram), out var packet));

            Assert.AreEqual(datagram, Convert.ToHexStringLower(PacketRebuilder.Rebuild(packet)));
        }

        [TestMethod]
        public void Writer_ReproducesTheHandshake()
        {
            var buffer = new byte[WireFormat.MaxDatagramSize];

            var writer = new PacketWriter(buffer);
            writer.WriteConnectRequest(Convert.FromHexString(ConnectRequest).AsSpan(WireFormat.HeaderSize));
            var length = writer.Finish(sequence: 0, ServerId, time: 0, Iteration);

            Assert.AreEqual(ConnectRequest, Convert.ToHexStringLower(buffer, 0, length));

            writer = new PacketWriter(buffer);
            writer.WriteConnectResponse(Cookie);
            length = writer.Finish(sequence: 0, ClientId, time: 0, Iteration);

            Assert.AreEqual(ConnectResponse, Convert.ToHexStringLower(buffer, 0, length));
        }

        [TestMethod]
        public void Writer_ReproducesTheServersSequencedPackets()
        {
            var keys = new KeyStream(ServerSeed);
            var buffer = new byte[WireFormat.MaxDatagramSize];

            var writer = new PacketWriter(buffer);
            writer.WriteFragment(sequence: 7, id: 0x030B0008, count: 1, index: 0, DatabaseQueue, FragmentData);
            var length = writer.Finish(sequence: 3, ServerId, time: 3, Iteration, keys[3]);

            Assert.AreEqual(ServerSequence3, Convert.ToHexStringLower(buffer, 0, length));

            writer = new PacketWriter(buffer);
            writer.WriteAck(3);
            writer.WriteFlow(bytesReceived: 120, interval: 1);
            length = writer.Finish(sequence: 4, ServerId, time: 5, Iteration, keys[4]);

            Assert.AreEqual(ServerSequence4, Convert.ToHexStringLower(buffer, 0, length));

            writer = new PacketWriter(buffer);
            writer.WriteAck(4);
            writer.WriteEchoResponse(BitConverter.ToSingle(Convert.FromHexString("70ed8f40")), BitConverter.ToSingle(Convert.FromHexString("9217823f")));
            writer.WriteFlow(bytesReceived: 46, interval: 4);
            length = writer.Finish(sequence: 5, ServerId, time: 9, Iteration, keys[5]);

            Assert.AreEqual(ServerSequence5, Convert.ToHexStringLower(buffer, 0, length));
        }

        [TestMethod]
        public void Writer_ReproducesTheClientsSequencedPackets()
        {
            var keys = new KeyStream(ClientSeed);
            var buffer = new byte[WireFormat.MaxDatagramSize];

            var writer = new PacketWriter(buffer);
            writer.WriteFlow(bytesReceived: 464, interval: 2);
            writer.WriteFragment(sequence: 2, id: 0x23000002, count: 1, index: 0, DatabaseQueue, FragmentData);
            var length = writer.Finish(sequence: 3, ClientId, time: 4, Iteration, keys[3]);

            Assert.AreEqual(ClientSequence3, Convert.ToHexStringLower(buffer, 0, length));

            writer = new PacketWriter(buffer);
            writer.WriteAck(4);
            writer.WriteTimeSync(BitConverter.ToDouble(Convert.FromHexString("76bbb07ac3f3bf41")));
            writer.WriteEchoRequest(BitConverter.ToSingle(Convert.FromHexString("70ed8f40")));
            writer.WriteFlow(bytesReceived: 40, interval: 3);
            length = writer.Finish(sequence: 4, ClientId, time: 7, Iteration, keys[4]);

            Assert.AreEqual(ClientSequence4, Convert.ToHexStringLower(buffer, 0, length));
        }

        [TestMethod]
        public void DamagedPackets_AreRejectedOrFailTheirKey()
        {
            var datagram = Convert.FromHexString(ServerSequence3);

            // One byte short, so the size in the header no longer matches
            Assert.IsFalse(InboundPacket.TryParse(datagram.AsSpan(0, datagram.Length - 1), out _));

            // A flag that nobody sends
            var unknownFlag = (byte[])datagram.Clone();
            unknownFlag[4] |= 0x08;
            Assert.IsFalse(InboundPacket.TryParse(unknownFlag, out _));

            // A changed data byte parses, but no longer matches its key
            var changed = (byte[])datagram.Clone();
            changed[changed.Length - 1] ^= 0x01;
            Assert.IsTrue(InboundPacket.TryParse(changed, out var packet));
            Assert.AreNotEqual(new KeyStream(ServerSeed)[3], packet.ChecksumKey);
        }

        private static void AssertKey(KeyStream keys, string datagram)
        {
            Assert.IsTrue(InboundPacket.TryParse(Convert.FromHexString(datagram), out var packet));
            Assert.IsTrue(packet.Has(PacketHeaderFlags.EncryptedChecksum));

            Assert.AreEqual(keys[packet.Sequence], packet.ChecksumKey, $"Sequence {packet.Sequence}");
        }
    }
}
