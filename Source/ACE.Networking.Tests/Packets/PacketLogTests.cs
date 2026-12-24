using System;
using System.Buffers.Binary;
using System.Net;
using System.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    [TestClass]
    public class PacketLogTests
    {
        [TestMethod]
        public void ADatagram_IsDescribedByItsHeader_ThenItsBytes()
        {
            var datagram = Datagram(PacketHeaderFlags.EncryptedChecksum | PacketHeaderFlags.BlobFragments, "Seventeen letters");

            var lines = PacketLog.Describe(datagram).Split(Environment.NewLine);

            Assert.AreEqual("sequence 12, flags EncryptedChecksum, BlobFragments, checksum BADD70DD, id 3, time 120, size 17, iteration 14", lines[0]);

            // 37 bytes are two lines of sixteen and one of five
            Assert.HasCount(4, lines);
            Assert.AreEqual("0000  0C 00 00 00 06 00 00 00 DD 70 DD BA 03 00 78 00  .........p....x.", lines[1]);
            Assert.AreEqual("0010  11 00 0E 00 53 65 76 65 6E 74 65 65 6E 20 6C 65  ....Seventeen le", lines[2]);
            Assert.AreEqual("0020  74 74 65 72 73                                   tters", lines[3]);
        }

        [TestMethod]
        public void ALoginRequest_IsDescribedWithoutItsBytes()
        {
            var datagram = Datagram(PacketHeaderFlags.LoginRequest, "account and password");

            var text = PacketLog.Describe(datagram);

            Assert.AreEqual("sequence 12, flags LoginRequest, checksum BADD70DD, id 3, time 120, size 20, iteration 14, bytes left out", text);
        }

        [TestMethod]
        public void ADatagram_ThatIsTooShortForAHeader_IsDescribedByItsBytes()
        {
            var lines = PacketLog.Describe(new byte[] { 1, 2, 3 }).Split(Environment.NewLine);

            Assert.AreEqual("too short for a header", lines[0]);
            Assert.AreEqual("0000  01 02 03                                         ...", lines[1]);

            Assert.AreEqual("too short for a header", PacketLog.Describe(ReadOnlySpan<byte>.Empty));
        }

        [TestMethod]
        public void TheLog_IsOffUntilItIsConfigured_AndCostsNothingThen()
        {
            Assert.IsFalse(PacketLog.IsEnabled);

            var datagram = Datagram(PacketHeaderFlags.BlobFragments, "text");
            var local = new IPEndPoint(IPAddress.Loopback, 9000);
            var remote = new IPEndPoint(IPAddress.Loopback, 9001).Serialize();

            PacketLog.Received(datagram, remote, local);
            PacketLog.Sent(datagram, local, remote);

            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var i = 0; i < 1000; i++)
            {
                PacketLog.Received(datagram, remote, local);
                PacketLog.Sent(datagram, local, remote);
            }

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private static byte[] Datagram(PacketHeaderFlags flags, string payload)
        {
            var datagram = new byte[WireFormat.HeaderSize + payload.Length];

            BinaryPrimitives.WriteUInt32LittleEndian(datagram, 12);
            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(4), (uint)flags);
            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(8), 0xBADD70DD);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(12), 3);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(14), 120);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(16), (ushort)payload.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(18), 14);

            Encoding.ASCII.GetBytes(payload, datagram.AsSpan(WireFormat.HeaderSize));

            return datagram;
        }
    }
}
