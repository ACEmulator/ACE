using System;
using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Connection
{
    [TestClass]
    public class SentPacketStoreTests
    {
        [TestMethod]
        public void APacket_IsKeptUntilALaterOneIsAcknowledged()
        {
            var store = new SentPacketStore(maxBytes: 100000);

            for (var sequence = 2u; sequence <= 10; sequence++)
                store.Add(sequence, Packet(sequence, 20 + (int)sequence), time: sequence);

            Assert.AreEqual(9, store.Count);
            Assert.AreEqual(2u, store.Oldest);

            for (var sequence = 2u; sequence <= 10; sequence++)
            {
                Assert.IsTrue(store.TryGet(sequence, out var datagram, out var time));
                Assert.IsTrue(datagram.SequenceEqual(Packet(sequence, 20 + (int)sequence)));
                Assert.AreEqual(sequence, time);
            }

            Assert.IsFalse(store.TryGet(1, out _, out _));
            Assert.IsFalse(store.TryGet(11, out _, out _));

            // The packet with the acknowledged sequence itself stays
            store.Acknowledge(5);

            Assert.AreEqual(6, store.Count);
            Assert.AreEqual(5u, store.Oldest);
            Assert.IsFalse(store.TryGet(4, out _, out _));
            Assert.IsTrue(store.TryGet(5, out var kept, out _));
            Assert.IsTrue(kept.SequenceEqual(Packet(5, 25)));

            // An older acknowledgement changes nothing
            store.Acknowledge(3);

            Assert.AreEqual(6, store.Count);

            store.Acknowledge(500);

            Assert.AreEqual(0, store.Count);
            Assert.AreEqual(0, store.Bytes);
            Assert.IsFalse(store.TryGet(10, out _, out _));

            // An empty store takes any sequence
            store.Add(40, Packet(40, 30), time: 1);

            Assert.IsTrue(store.TryGet(40, out kept, out _));
            Assert.IsTrue(kept.SequenceEqual(Packet(40, 30)));
        }

        [TestMethod]
        public void APacketThatDoesNotFollowTheLast_IsRefused()
        {
            var store = new SentPacketStore(maxBytes: 100000);

            store.Add(2, Packet(2, 20), time: 0);

            Assert.ThrowsExactly<ArgumentException>(() => store.Add(4, Packet(4, 20), time: 0));
            Assert.ThrowsExactly<ArgumentException>(() => store.Add(2, Packet(2, 20), time: 0));
            Assert.ThrowsExactly<ArgumentException>(() => store.Add(3, new byte[WireFormat.HeaderSize - 1], time: 0));
            Assert.ThrowsExactly<ArgumentException>(() => store.Add(3, new byte[WireFormat.MaxDatagramSize + 1], time: 0));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new SentPacketStore(maxBytes: WireFormat.MaxDatagramSize - 1));

            store.Add(3, Packet(3, 20), time: 0);

            Assert.AreEqual(2, store.Count);
        }

        [TestMethod]
        public void RemoveOlderThan_RemovesByTheTimeOfSending()
        {
            var store = new SentPacketStore(maxBytes: 100000);

            for (var sequence = 2u; sequence <= 10; sequence++)
                store.Add(sequence, Packet(sequence, 40), time: sequence * 10);

            store.RemoveOlderThan(50);

            Assert.AreEqual(5u, store.Oldest);
            Assert.AreEqual(6, store.Count);

            store.RemoveOlderThan(1000);

            Assert.AreEqual(0, store.Count);
        }

        [TestMethod]
        public void OverTheLimit_TheOldestPacketsGiveWay()
        {
            var store = new SentPacketStore(maxBytes: 1000);

            for (var sequence = 2u; sequence < 200; sequence++)
            {
                store.Add(sequence, Packet(sequence, 100 + (int)(sequence % 7)), time: 0);

                Assert.IsLessThanOrEqualTo(1000, store.Bytes);
                Assert.IsTrue(store.TryGet(sequence, out var datagram, out _));
                Assert.IsTrue(datagram.SequenceEqual(Packet(sequence, 100 + (int)(sequence % 7))));
            }

            Assert.AreEqual(9, store.Count);
            Assert.AreEqual(191u, store.Oldest);
        }

        /// <summary>
        /// Packets are added and acknowledged at changing rates, so the buffer fills, is used in a circle and grows. Each packet stays as it was added.
        /// </summary>
        [TestMethod]
        [DataRow(2u)]
        [DataRow(0xFFFFF000u)]
        public void PacketsStayAsTheyWereAdded(uint firstSequence)
        {
            var random = new Random(31);
            var store = new SentPacketStore(maxBytes: 200000);
            var model = new Queue<(uint Sequence, byte[] Datagram, double Time)>();

            var next = firstSequence;
            var modelBytes = 0;
            var largestCapacity = 0;

            for (var step = 0; step < 200000; step++)
            {
                // Long stretches in which more is added than acknowledged, and the other way round
                var adding = (step / 3000) % 2 == 0 ? 60 : 40;

                if (random.Next(100) < adding)
                {
                    var datagram = Packet(next, random.Next(4) == 0 ? WireFormat.MaxDatagramSize : random.Next(WireFormat.HeaderSize, WireFormat.MaxDatagramSize + 1));

                    while (modelBytes > 200000 - datagram.Length)
                        modelBytes -= model.Dequeue().Datagram.Length;

                    store.Add(next, datagram, step);
                    model.Enqueue((next, datagram, step));
                    modelBytes += datagram.Length;

                    next++;
                }
                else if (model.Count > 0)
                {
                    var acknowledged = model.Peek().Sequence + (uint)random.Next(Math.Min(model.Count, 12) + 1);

                    store.Acknowledge(acknowledged);

                    while (model.Count > 0 && model.Peek().Sequence != acknowledged)
                        modelBytes -= model.Dequeue().Datagram.Length;
                }

                Assert.AreEqual(model.Count, store.Count, $"Step {step}");
                Assert.AreEqual(modelBytes, store.Bytes, $"Step {step}");

                largestCapacity = Math.Max(largestCapacity, store.Capacity);

                if (step % 50 != 0)
                    continue;

                foreach (var (sequence, datagram, time) in model)
                {
                    Assert.IsTrue(store.TryGet(sequence, out var kept, out var keptTime), $"Step {step}, packet {sequence}");
                    Assert.IsTrue(kept.SequenceEqual(datagram), $"Step {step}, packet {sequence}");
                    Assert.AreEqual(time, keptTime);
                }

                if (model.Count > 0)
                    Assert.IsFalse(store.TryGet(model.Peek().Sequence - 1, out _, out _), $"Step {step}");

                Assert.IsFalse(store.TryGet(next, out _, out _), $"Step {step}");
            }

            // The buffer stays near what the packets needed at their most
            Assert.IsGreaterThan(4096, largestCapacity);
            Assert.IsLessThanOrEqualTo(2 * 200000 + 4096, largestCapacity);
        }

        /// <summary>
        /// With three packets kept at any time, the place of the next one goes round the first buffer many times, and the buffer never grows.
        /// </summary>
        [TestMethod]
        public void TheBufferIsUsedInACircle()
        {
            var store = new SentPacketStore(maxBytes: 100000);

            for (var sequence = 2u; sequence < 5000; sequence++)
            {
                store.Add(sequence, Packet(sequence, Length(sequence)), time: 0);
                store.Acknowledge(sequence - 2);

                for (var kept = Math.Max(2, sequence - 2); kept <= sequence; kept++)
                {
                    Assert.IsTrue(store.TryGet(kept, out var datagram, out _), $"Packet {kept}");
                    Assert.IsTrue(datagram.SequenceEqual(Packet(kept, Length(kept))), $"Packet {kept}");
                }
            }

            Assert.AreEqual(3, store.Count);
            Assert.AreEqual(4096, store.Capacity);

            static int Length(uint sequence) => WireFormat.HeaderSize + (int)(sequence * 37 % 465);
        }

        [TestMethod]
        public void KeepingPackets_AllocatesNothingOnceTheBufferHasItsSize()
        {
            var store = new SentPacketStore(maxBytes: 100000);
            var datagram = Packet(1, 200);

            var sequence = 2u;

            for (var i = 0; i < 100; i++)
                Cycle(store, ref sequence, datagram);

            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var i = 0; i < 1000; i++)
                Cycle(store, ref sequence, datagram);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
            Assert.AreEqual(1, store.Count);
        }

        /// <summary>
        /// 60 packets, then the acknowledgement of all of them, as a client sends one every two seconds
        /// </summary>
        private static void Cycle(SentPacketStore store, ref uint sequence, byte[] datagram)
        {
            for (var i = 0; i < 60; i++)
                store.Add(sequence++, datagram, time: 0);

            store.Acknowledge(sequence - 1);
        }

        private static byte[] Packet(uint sequence, int length)
        {
            var packet = new byte[length];

            for (var i = 0; i < length; i++)
                packet[i] = (byte)(sequence * 17 + i);

            return packet;
        }
    }
}
