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
            var store = new SentPacketStore(maxBytes: 100000, retainedBytes: 65536);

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
            store.Acknowledge(5, now: 0);

            Assert.AreEqual(6, store.Count);
            Assert.AreEqual(5u, store.Oldest);
            Assert.IsFalse(store.TryGet(4, out _, out _));
            Assert.IsTrue(store.TryGet(5, out var kept, out _));
            Assert.IsTrue(kept.SequenceEqual(Packet(5, 25)));

            // An older acknowledgement changes nothing
            store.Acknowledge(3, now: 0);

            Assert.AreEqual(6, store.Count);

            store.Acknowledge(500, now: 0);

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
            var store = new SentPacketStore(maxBytes: 100000, retainedBytes: 65536);

            store.Add(2, Packet(2, 20), time: 0);

            Assert.ThrowsExactly<ArgumentException>(() => store.Add(4, Packet(4, 20), time: 0));
            Assert.ThrowsExactly<ArgumentException>(() => store.Add(2, Packet(2, 20), time: 0));
            Assert.ThrowsExactly<ArgumentException>(() => store.Add(3, new byte[WireFormat.HeaderSize - 1], time: 0));
            Assert.ThrowsExactly<ArgumentException>(() => store.Add(3, new byte[WireFormat.MaxDatagramSize + 1], time: 0));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new SentPacketStore(maxBytes: WireFormat.MaxDatagramSize - 1, retainedBytes: 65536));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new SentPacketStore(maxBytes: 100000, retainedBytes: -1));

            store.Add(3, Packet(3, 20), time: 0);

            Assert.AreEqual(2, store.Count);
        }

        [TestMethod]
        public void RemoveOlderThan_RemovesByTheTimeOfSending()
        {
            var store = new SentPacketStore(maxBytes: 100000, retainedBytes: 65536);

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
            var store = new SentPacketStore(maxBytes: 1000, retainedBytes: 65536);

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
        /// Packets are added and acknowledged at changing rates, so the buffer fills, is used in a circle and grows. Each packet stays as it was added.<para />
        /// The step is the time. With a retained size of 0 the buffer is also given back, whenever the packets of 30 steps would have fitted twice into a smaller one.
        /// </summary>
        [TestMethod]
        [DataRow(2u, 1000000)]
        [DataRow(0xFFFFF000u, 1000000)]
        [DataRow(2u, 0)]
        [DataRow(0xFFFFF000u, 0)]
        public void PacketsStayAsTheyWereAdded(uint firstSequence, int retainedBytes)
        {
            var random = new Random(31);
            var store = new SentPacketStore(maxBytes: 200000, retainedBytes);
            var model = new Queue<(uint Sequence, byte[] Datagram, double Time)>();

            var next = firstSequence;
            var modelBytes = 0;
            var largestCapacity = 0;
            var capacity = 0;
            var timesGivenBack = 0;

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

                    store.Acknowledge(acknowledged, now: step);

                    while (model.Count > 0 && model.Peek().Sequence != acknowledged)
                        modelBytes -= model.Dequeue().Datagram.Length;
                }

                Assert.AreEqual(model.Count, store.Count, $"Step {step}");
                Assert.AreEqual(modelBytes, store.Bytes, $"Step {step}");

                largestCapacity = Math.Max(largestCapacity, store.Capacity);

                if (store.Capacity < capacity)
                {
                    timesGivenBack++;

                    // what is left has room
                    Assert.IsLessThanOrEqualTo(store.Capacity / 2, store.Bytes, $"Step {step}");
                }

                capacity = store.Capacity;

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

            if (retainedBytes == 0)
                Assert.IsGreaterThan(100, timesGivenBack);
            else
                Assert.AreEqual(0, timesGivenBack);
        }

        /// <summary>
        /// A burst makes the buffer large. It stays for the bursts that may follow, and half a minute later it goes down to what the packets since then needed twice over,
        /// and to the retained size in the end. The packets that are left stay as they were added.
        /// </summary>
        [TestMethod]
        public void HalfAMinuteAfterABurst_TheBufferIsGivenBack()
        {
            var store = new SentPacketStore(maxBytes: 4 * 1024 * 1024, retainedBytes: 16384);

            for (var sequence = 2u; sequence < 1002; sequence++)
                store.Add(sequence, Packet(sequence, 400), time: 100);

            Assert.AreEqual(524288, store.Capacity);

            // The burst is acknowledged. It was in the half minute that ends here, so the buffer stays.
            store.Acknowledge(1001, now: 101);

            Assert.AreEqual(1, store.Count);
            Assert.AreEqual(524288, store.Capacity);

            store.Acknowledge(1001, now: 120);

            Assert.AreEqual(524288, store.Capacity);

            // 100 packets at the most since then, 40,000 bytes: the first buffer of twice that
            for (var sequence = 1002u; sequence < 1101; sequence++)
                store.Add(sequence, Packet(sequence, 400), time: 121);

            store.Acknowledge(1050, now: 130.9);

            Assert.AreEqual(524288, store.Capacity);

            store.Acknowledge(1050, now: 131);

            Assert.AreEqual(51, store.Count);
            Assert.AreEqual(131072, store.Capacity);

            for (var sequence = 1050u; sequence < 1101; sequence++)
            {
                Assert.IsTrue(store.TryGet(sequence, out var datagram, out _), $"Packet {sequence}");
                Assert.IsTrue(datagram.SequenceEqual(Packet(sequence, 400)), $"Packet {sequence}");
            }

            // 51 packets at the most in the next half minute, and one in the half minute after it
            store.Acknowledge(1100, now: 161);

            Assert.AreEqual(65536, store.Capacity);

            store.Acknowledge(1100, now: 191);

            Assert.AreEqual(1, store.Count);
            Assert.AreEqual(16384, store.Capacity);
            Assert.IsTrue(store.TryGet(1100, out var last, out _));
            Assert.IsTrue(last.SequenceEqual(Packet(1100, 400)));

            // and the store goes on from there
            for (var sequence = 1101u; sequence < 1200; sequence++)
                store.Add(sequence, Packet(sequence, 400), time: 192);

            for (var sequence = 1100u; sequence < 1200; sequence++)
            {
                Assert.IsTrue(store.TryGet(sequence, out var datagram, out _), $"Packet {sequence}");
                Assert.IsTrue(datagram.SequenceEqual(Packet(sequence, 400)), $"Packet {sequence}");
            }
        }

        /// <summary>
        /// The packets lie across the end of the buffer when it is given back.
        /// </summary>
        [TestMethod]
        public void TheBufferIsGivenBack_WithThePacketsAcrossItsEnd()
        {
            var store = new SentPacketStore(maxBytes: 4 * 1024 * 1024, retainedBytes: 4096);

            // 100 packets fill most of a buffer of 32768 bytes
            for (var sequence = 2u; sequence < 102; sequence++)
                store.Add(sequence, Packet(sequence, 300), time: 0);

            Assert.AreEqual(32768, store.Capacity);

            // 10 are left at its end. Of 15 more, 9 fit behind them and 6 go to its start.
            store.Acknowledge(92, now: 31);

            for (var sequence = 102u; sequence < 117; sequence++)
                store.Add(sequence, Packet(sequence, 300), time: 32);

            Assert.AreEqual(32768, store.Capacity);

            // 25 packets at the most in this half minute, 7,500 bytes
            store.Acknowledge(95, now: 61);

            Assert.AreEqual(22, store.Count);
            Assert.AreEqual(16384, store.Capacity);

            for (var sequence = 95u; sequence < 117; sequence++)
            {
                Assert.IsTrue(store.TryGet(sequence, out var datagram, out _), $"Packet {sequence}");
                Assert.IsTrue(datagram.SequenceEqual(Packet(sequence, 300)), $"Packet {sequence}");
            }
        }

        [TestMethod]
        public void ABufferOfTheRetainedSize_IsKept()
        {
            var store = new SentPacketStore(maxBytes: 4 * 1024 * 1024, retainedBytes: 65536);

            for (var sequence = 2u; sequence < 152; sequence++)
                store.Add(sequence, Packet(sequence, 400), time: sequence);

            Assert.AreEqual(65536, store.Capacity);

            store.Acknowledge(151, now: 200);
            store.Acknowledge(151, now: 300);

            Assert.AreEqual(1, store.Count);
            Assert.AreEqual(65536, store.Capacity);

            store.Clear();

            Assert.AreEqual(0, store.Count);
            Assert.AreEqual(65536, store.Capacity);
        }

        [TestMethod]
        public void Clear_GivesUpABufferLargerThanTheRetainedSize()
        {
            var store = new SentPacketStore(maxBytes: 4 * 1024 * 1024, retainedBytes: 16384);

            for (var sequence = 2u; sequence < 502; sequence++)
                store.Add(sequence, Packet(sequence, 400), time: sequence);

            Assert.AreEqual(262144, store.Capacity);

            store.Clear();

            Assert.AreEqual(0, store.Count);
            Assert.AreEqual(0, store.Capacity);

            for (var sequence = 7u; sequence < 507; sequence++)
                store.Add(sequence, Packet(sequence, 400), time: sequence);

            Assert.AreEqual(500, store.Count);
            Assert.AreEqual(262144, store.Capacity);

            for (var sequence = 7u; sequence < 507; sequence++)
            {
                Assert.IsTrue(store.TryGet(sequence, out var datagram, out _), $"Packet {sequence}");
                Assert.IsTrue(datagram.SequenceEqual(Packet(sequence, 400)), $"Packet {sequence}");
            }
        }

        /// <summary>
        /// 100,000 bytes of packets every two seconds, each time acknowledged, with a retained size far below that.
        /// The buffer that the bursts need stays, so the store allocates nothing: given up after each burst, it would be allocated again for the next.
        /// </summary>
        [TestMethod]
        public void BurstsThatComeAgain_KeepTheirBuffer()
        {
            var store = new SentPacketStore(maxBytes: 4 * 1024 * 1024, retainedBytes: 16384);
            var datagram = Packet(1, 400);

            var sequence = 2u;
            var now = 0.0;

            for (var i = 0; i < 100; i++)
                Burst(store, ref sequence, ref now, datagram);

            var capacity = store.Capacity;
            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var i = 0; i < 1000; i++)
                Burst(store, ref sequence, ref now, datagram);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
            Assert.AreEqual(1, store.Count);
            Assert.AreEqual(131072, capacity);
            Assert.AreEqual(131072, store.Capacity);

            static void Burst(SentPacketStore store, ref uint sequence, ref double now, byte[] datagram)
            {
                for (var i = 0; i < 250; i++)
                    store.Add(sequence++, datagram, now);

                now += 2;

                store.Acknowledge(sequence - 1, now);
            }
        }

        /// <summary>
        /// With three packets kept at any time, the place of the next one goes round the first buffer many times, and the buffer never grows.
        /// </summary>
        [TestMethod]
        public void TheBufferIsUsedInACircle()
        {
            var store = new SentPacketStore(maxBytes: 100000, retainedBytes: 65536);

            for (var sequence = 2u; sequence < 5000; sequence++)
            {
                store.Add(sequence, Packet(sequence, Length(sequence)), time: 0);
                store.Acknowledge(sequence - 2, now: 0);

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
            var store = new SentPacketStore(maxBytes: 100000, retainedBytes: 65536);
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

            store.Acknowledge(sequence - 1, now: 0);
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
