using System;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    [TestClass]
    public class AllocationTests
    {
        /// <summary>
        /// A packet is read where it arrived and written where it leaves from. Neither takes memory from the heap.
        /// </summary>
        [TestMethod]
        public void ReadingAndWritingAPacket_AllocatesNothing()
        {
            var received = new byte[WireFormat.MaxDatagramSize];
            var receivedLength = Write(received, new byte[40]);

            var sent = new byte[WireFormat.MaxDatagramSize];
            var data = new byte[40];

            // Once before the measurement, for what the first call of a method costs
            Assert.IsGreaterThan(0u, ReadAndWrite(received.AsSpan(0, receivedLength), sent, data));

            var before = GC.GetAllocatedBytesForCurrentThread();

            var sum = 0u;

            for (var i = 0; i < 1000; i++)
                sum += ReadAndWrite(received.AsSpan(0, receivedLength), sent, data);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
            Assert.IsGreaterThan(0u, sum);
        }

        private static uint ReadAndWrite(ReadOnlySpan<byte> received, byte[] sent, byte[] data)
        {
            if (!InboundPacket.TryParse(received, out var packet))
                return 0;

            var sum = packet.AckSequence + packet.RetransmitRequest[0] + packet.ChecksumKey;

            foreach (var fragment in packet.GetFragments())
                sum += fragment.Sequence + (uint)fragment.Data.Length;

            return sum + (uint)Write(sent, data);
        }

        private static int Write(byte[] buffer, byte[] data)
        {
            Span<uint> sequences = stackalloc uint[] { 7, 9 };

            var writer = new PacketWriter(buffer);

            writer.WriteRetransmitRequest(sequences);
            writer.WriteAck(1234);
            writer.WriteTimeSync(5678.25);
            writer.WriteEchoResponse(3.25f, 0.75f);
            writer.WriteFlow(4321, 77);
            writer.WriteFragment(sequence: 100, id: 0x80000000, count: 1, index: 0, queue: 9, data);
            writer.WriteFragment(sequence: 101, id: 0x80000000, count: 1, index: 0, queue: 4, data);

            return writer.Finish(sequence: 5, id: 11, time: 500, iteration: 2, checksumKey: 0xCAFEF00D);
        }
    }
}
