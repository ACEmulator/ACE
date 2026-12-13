using System;
using System.Buffers.Binary;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Network;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// ServerPacket.CreateReadyToSendPacket writes the datagram of a packet: the header, then the optional headers in Data, then the fragments.<para />
    /// NetworkSession no longer sends through it, so nothing else in the server shows when it breaks.
    /// </summary>
    [TestClass]
    public class ServerPacketTests
    {
        [TestMethod]
        public void WritesTheHeaderTheOptionalHeadersAndTheFragments()
        {
            const uint key = 0xCAFEF00D;

            var packet = new ServerPacket();
            packet.Header.Flags = PacketHeaderFlags.EncryptedChecksum | PacketHeaderFlags.BlobFragments | PacketHeaderFlags.AckSequence;
            packet.Header.Sequence = 0x01020304;
            packet.Header.Id = 0x0B0C;
            packet.Header.Time = 0x0D0E;
            packet.Header.Iteration = 1;
            packet.InitializeDataWriter();
            packet.DataWriter.Write(0x11223344u);
            packet.Fragments.Add(Fragment(0x21, 2, 1, 9, new byte[] { 1, 2, 3, 4, 5 }));
            packet.Fragments.Add(Fragment(0x22, 1, 0, 3, new byte[] { 6, 7, 8 }));
            packet.IssacXor = key;

            var buffer = new byte[128];
            Array.Fill(buffer, (byte)0xEE);
            packet.CreateReadyToSendPacket(buffer, out var size);

            var expected = new byte[]
            {
                // The header. Its checksum is checked below.
                0x04, 0x03, 0x02, 0x01,   0x06, 0x40, 0x00, 0x00,   0, 0, 0, 0,   0x0C, 0x0B,   0x0E, 0x0D,   44, 0,   1, 0,
                // The optional header: the ack
                0x44, 0x33, 0x22, 0x11,
                // The first fragment: sequence, id, count, size, index, queue, data
                0x21, 0, 0, 0,   0, 0, 0, 0x80,   2, 0,   21, 0,   1, 0,   9, 0,   1, 2, 3, 4, 5,
                // The second
                0x22, 0, 0, 0,   0, 0, 0, 0x80,   1, 0,   19, 0,   0, 0,   3, 0,   6, 7, 8,
            };

            Assert.AreEqual(expected.Length, size);
            Assert.AreEqual((ushort)44, packet.Header.Size);

            // The header is hashed with a fixed value in the place of its checksum. The key goes over the hash of everything behind the header.
            var header = buffer.AsSpan(0, 20).ToArray();
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), 0xBADD70DD);
            var payload = Hash32(buffer.AsSpan(20, 4)) + Hash32(buffer.AsSpan(24, 16)) + Hash32(buffer.AsSpan(40, 5)) + Hash32(buffer.AsSpan(45, 16)) + Hash32(buffer.AsSpan(61, 3));
            BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(8), Hash32(header) + (payload ^ key));

            CollectionAssert.AreEqual(expected, buffer.AsSpan(0, size).ToArray());
            Assert.AreEqual((byte)0xEE, buffer[size]);
        }

        [TestMethod]
        public void WritesAPacketThatIsOnlyAHeader()
        {
            var packet = new ServerPacket();
            packet.Header.Flags = PacketHeaderFlags.Disconnect;
            packet.Header.Sequence = 7;
            packet.Header.Id = 2;
            packet.Header.Iteration = 1;

            var buffer = new byte[64];
            packet.CreateReadyToSendPacket(buffer, out var size);

            Assert.AreEqual(20, size);

            var expected = new byte[] { 7, 0, 0, 0,   0x00, 0x80, 0x00, 0x00,   0, 0, 0, 0,   2, 0,   0, 0,   0, 0,   1, 0 };
            var header = (byte[])expected.Clone();
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), 0xBADD70DD);
            BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(8), Hash32(header));

            CollectionAssert.AreEqual(expected, buffer.AsSpan(0, size).ToArray());
        }

        private static ServerPacketFragment Fragment(uint sequence, ushort count, ushort index, ushort queue, byte[] data)
        {
            var fragment = new ServerPacketFragment(data);
            fragment.Header.Sequence = sequence;
            fragment.Header.Id = 0x80000000;
            fragment.Header.Count = count;
            fragment.Header.Index = index;
            fragment.Header.Queue = queue;
            return fragment;
        }

        /// <summary>
        /// The protocol's hash, written out here so that the test does not lean on the server's own
        /// </summary>
        private static uint Hash32(ReadOnlySpan<byte> data)
        {
            var hash = (uint)data.Length << 16;

            var i = 0;
            for (; i + 4 <= data.Length; i += 4)
                hash += BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(i));

            for (var shift = 24; i < data.Length; i++, shift -= 8)
                hash += (uint)data[i] << shift;

            return hash;
        }
    }
}
