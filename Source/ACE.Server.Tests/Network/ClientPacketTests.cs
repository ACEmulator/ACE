using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Network;
using ACE.Server.Network.Packets;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// ClientPacket.Unpack reads a packet straight from the buffer. The packets of the handshake still go through a BinaryReader,
    /// and PacketHeaderOptional and ClientPacketFragment keep their BinaryReader overloads. Both ways must read the same.
    /// </summary>
    [TestClass]
    public class ClientPacketTests
    {
        private const PacketHeaderFlags Handshake = PacketHeaderFlags.LoginRequest | PacketHeaderFlags.WorldLoginRequest | PacketHeaderFlags.ConnectResponse;

        [TestMethod]
        public void ReadsTheOptionalHeaderAndTheFragments()
        {
            var body = new List<byte>();
            body.AddRange(BitConverter.GetBytes(1234u));        // AckSequence
            body.AddRange(BitConverter.GetBytes(5678.25d));     // TimeSync
            body.AddRange(BitConverter.GetBytes(9.5f));         // EchoRequest
            body.AddRange(BitConverter.GetBytes(4321u));        // Flow
            body.AddRange(BitConverter.GetBytes((ushort)77));
            body.AddRange(Fragment(100, 3, new byte[] { 1, 2, 3, 4, 5 }));
            body.AddRange(Fragment(101, 4, new byte[0]));

            var buffer = Packet(PacketHeaderFlags.AckSequence | PacketHeaderFlags.TimeSync | PacketHeaderFlags.EchoRequest | PacketHeaderFlags.Flow | PacketHeaderFlags.BlobFragments, body.ToArray());

            var packet = new ClientPacket();
            Assert.IsTrue(packet.Unpack(buffer, buffer.Length));

            Assert.AreEqual(22u, packet.HeaderOptional.Size);
            Assert.AreEqual(1234u, packet.HeaderOptional.AckSequence);
            Assert.AreEqual(5678.25d, packet.HeaderOptional.TimeSynch);
            Assert.AreEqual(9.5f, packet.HeaderOptional.EchoRequestClientTime);
            Assert.AreEqual(4321u, packet.HeaderOptional.FlowBytes);
            Assert.AreEqual((ushort)77, packet.HeaderOptional.FlowInterval);

            Assert.HasCount(2, packet.Fragments);
            Assert.AreEqual(100u, packet.Fragments[0].Header.Sequence);
            Assert.AreEqual((ushort)3, packet.Fragments[0].Header.Queue);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, packet.Fragments[0].Data);
            Assert.AreEqual(101u, packet.Fragments[1].Header.Sequence);
            Assert.IsEmpty(packet.Fragments[1].Data);

            Assert.IsNull(packet.DataReader);
        }

        [TestMethod]
        public void KeepsTheReaderForTheHandshake()
        {
            var connectResponse = Packet(PacketHeaderFlags.ConnectResponse, BitConverter.GetBytes(0x1122334455667788ul));
            var packet = new ClientPacket();
            Assert.IsTrue(packet.Unpack(connectResponse, connectResponse.Length));
            Assert.AreEqual(0x1122334455667788ul, new PacketInboundConnectResponse(packet).Check);

            var worldLoginRequest = Packet(PacketHeaderFlags.WorldLoginRequest, BitConverter.GetBytes(0x8877665544332211ul));
            packet = new ClientPacket();
            Assert.IsTrue(packet.Unpack(worldLoginRequest, worldLoginRequest.Length));
            Assert.AreEqual(0x8877665544332211ul, new PacketInboundWorldLoginRequest(packet).ConnectionKey);
        }

        [TestMethod]
        public void TakesAFragmentThatThePacketCutsShort()
        {
            var fragment = Fragment(100, 3, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
            var body = fragment.AsSpan(0, fragment.Length - 3).ToArray();

            var buffer = Packet(PacketHeaderFlags.BlobFragments, body);

            var packet = new ClientPacket();
            Assert.IsTrue(packet.Unpack(buffer, buffer.Length));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, packet.Fragments[0].Data);

            AssertReadsAsTheReaderDoes(buffer, buffer.Length);
        }

        [TestMethod]
        public void ReadsAsTheReaderDoes()
        {
            var random = new Random(4589);
            var buffer = new byte[1024];
            var read = 0;

            for (var i = 0; i < 50000; i++)
            {
                var length = Generate(random, buffer);

                if (AssertReadsAsTheReaderDoes(buffer, length))
                    read++;
            }

            // The comparison is worth something only when both kinds are well represented
            Assert.IsGreaterThan(20000, read);
            Assert.IsLessThan(45000, read);
        }

        /// <summary>
        /// Returns whether the packet was valid
        /// </summary>
        private static bool AssertReadsAsTheReaderDoes(byte[] buffer, int length)
        {
            var packet = new ClientPacket();
            var valid = packet.Unpack(buffer, length);

            // What ClientPacket.Unpack did for every packet before it read from the buffer
            var header = new PacketHeader();
            header.Unpack(buffer);
            var optional = new PacketHeaderOptional();
            var fragments = new List<ClientPacketFragment>();
            var reader = new BinaryReader(new MemoryStream(buffer, PacketHeader.HeaderSize, header.Size, false, true));
            optional.Unpack(reader, header);
            var expected = optional.IsValid;

            if (expected && header.HasFlag(PacketHeaderFlags.BlobFragments))
            {
                while (expected && reader.BaseStream.Position != reader.BaseStream.Length)
                {
                    try
                    {
                        var fragment = new ClientPacketFragment();
                        expected = fragment.Unpack(reader);
                        if (expected)
                            fragments.Add(fragment);
                    }
                    catch (Exception)
                    {
                        expected = false;
                    }
                }
            }

            Assert.AreEqual(expected, valid);
            Assert.AreEqual(optional.IsValid, packet.HeaderOptional.IsValid);
            Assert.HasCount(fragments.Count, packet.Fragments);

            if (!valid)
                return false;

            Assert.AreEqual(optional.Size, packet.HeaderOptional.Size);
            Assert.AreEqual(optional.AckSequence, packet.HeaderOptional.AckSequence);
            Assert.AreEqual(BitConverter.DoubleToUInt64Bits(optional.TimeSynch), BitConverter.DoubleToUInt64Bits(packet.HeaderOptional.TimeSynch));
            Assert.AreEqual(BitConverter.SingleToUInt32Bits(optional.EchoRequestClientTime), BitConverter.SingleToUInt32Bits(packet.HeaderOptional.EchoRequestClientTime));
            Assert.AreEqual(optional.FlowBytes, packet.HeaderOptional.FlowBytes);
            Assert.AreEqual(optional.FlowInterval, packet.HeaderOptional.FlowInterval);
            CollectionAssert.AreEqual(optional.RetransmitData, packet.HeaderOptional.RetransmitData);
            Assert.AreEqual(optional.CalculateHash32(), packet.HeaderOptional.CalculateHash32());
            Assert.AreEqual(optional.ToString(), packet.HeaderOptional.ToString());

            for (var i = 0; i < fragments.Count; i++)
            {
                var fragment = (ClientPacketFragment)packet.Fragments[i];

                Assert.AreEqual(fragments[i].Header.Sequence, fragment.Header.Sequence);
                Assert.AreEqual(fragments[i].Header.Id, fragment.Header.Id);
                Assert.AreEqual(fragments[i].Header.Count, fragment.Header.Count);
                Assert.AreEqual(fragments[i].Header.Size, fragment.Header.Size);
                Assert.AreEqual(fragments[i].Header.Index, fragment.Header.Index);
                Assert.AreEqual(fragments[i].Header.Queue, fragment.Header.Queue);
                CollectionAssert.AreEqual(fragments[i].Data, fragment.Data);
                Assert.AreEqual(fragments[i].CalculateHash32(), fragment.CalculateHash32());
            }

            return true;
        }

        private static byte[] Packet(PacketHeaderFlags flags, byte[] body)
        {
            var buffer = new byte[PacketHeader.HeaderSize + body.Length];

            new PacketHeader { Sequence = 5, Flags = flags, Id = 1, Size = (ushort)body.Length }.Pack(buffer);
            body.CopyTo(buffer, PacketHeader.HeaderSize);

            return buffer;
        }

        private static byte[] Fragment(uint sequence, ushort queue, byte[] data)
        {
            var buffer = new byte[PacketFragmentHeader.HeaderSize + data.Length];

            new PacketFragmentHeader { Sequence = sequence, Id = 0x80000000, Count = 1, Size = (ushort)buffer.Length, Queue = queue }.Pack(buffer);
            data.CopyTo(buffer, PacketFragmentHeader.HeaderSize);

            return buffer;
        }

        /// <summary>
        /// A packet with any of the flags that are read from the buffer, valid or broken: a count or a size that is wrong, or an end that comes early
        /// </summary>
        private static int Generate(Random random, byte[] buffer)
        {
            PacketHeaderFlags flags = 0;

            foreach (var flag in Enum.GetValues<PacketHeaderFlags>())
            {
                if ((flag & Handshake) == 0 && random.Next(4) == 0)
                    flags |= flag;
            }

            var position = PacketHeader.HeaderSize;

            void Bytes(int count)
            {
                random.NextBytes(buffer.AsSpan(position, count));
                position += count;
            }

            void Counted()
            {
                var count = random.Next(4);
                BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(position), random.Next(20) == 0 ? (uint)random.Next() : (uint)count);
                position += 4;
                Bytes(count * 4);
            }

            if (flags.HasFlag(PacketHeaderFlags.ServerSwitch)) Bytes(8);
            if (flags.HasFlag(PacketHeaderFlags.RequestRetransmit)) Counted();
            if (flags.HasFlag(PacketHeaderFlags.RejectRetransmit)) Counted();
            if (flags.HasFlag(PacketHeaderFlags.AckSequence)) Bytes(4);
            if (flags.HasFlag(PacketHeaderFlags.NetError)) Bytes(8);
            if (flags.HasFlag(PacketHeaderFlags.NetErrorDisconnect)) Bytes(8);
            if (flags.HasFlag(PacketHeaderFlags.CICMDCommand)) Bytes(8);
            if (flags.HasFlag(PacketHeaderFlags.TimeSync)) Bytes(8);
            if (flags.HasFlag(PacketHeaderFlags.EchoRequest)) Bytes(4);
            if (flags.HasFlag(PacketHeaderFlags.Flow)) Bytes(6);

            if (flags.HasFlag(PacketHeaderFlags.BlobFragments))
            {
                for (var i = random.Next(4); i > 0; i--)
                {
                    var data = random.Next(60);
                    var size = PacketFragmentHeader.HeaderSize + data;

                    var wrong = random.Next(40);
                    if (wrong == 0) size = random.Next(PacketFragmentHeader.HeaderSize);
                    else if (wrong == 1) size = random.Next(465, 600);
                    else if (wrong == 2) size += random.Next(1, 30);
                    else if (wrong == 3) size -= random.Next(Math.Min(data, 10) + 1);

                    new PacketFragmentHeader { Sequence = (uint)random.Next(), Id = (uint)random.Next(), Count = 1, Size = (ushort)size }.Pack(buffer, position);
                    position += PacketFragmentHeader.HeaderSize;
                    Bytes(data);
                }
            }

            var length = position;

            if (random.Next(8) == 0)
                length = random.Next(PacketHeader.HeaderSize, length + 1);

            new PacketHeader { Sequence = (uint)random.Next(), Flags = flags, Size = (ushort)(length - PacketHeader.HeaderSize) }.Pack(buffer);

            return length;
        }
    }
}
