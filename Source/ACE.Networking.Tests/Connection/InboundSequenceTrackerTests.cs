using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Connection;
using ACE.Networking.Tests.Packets;

namespace ACE.Networking.Tests.Connection
{
    [TestClass]
    public class InboundSequenceTrackerTests
    {
        private const uint Seed = 0x540D82BA;

        [TestMethod]
        public void PacketsInOrder_TakeTheKeysInOrder()
        {
            var keys = new KeyStream(Seed);
            var tracker = NewTracker();

            Assert.AreEqual(1u, tracker.Highest);

            for (var sequence = 2u; sequence < 600; sequence++)
            {
                Assert.IsTrue(tracker.TryPeekKey(sequence, out var key));
                Assert.AreEqual(keys[sequence], key);

                tracker.Accept(sequence, encrypted: true);

                Assert.AreEqual(sequence, tracker.Highest);
                Assert.AreEqual(0, tracker.MissingCount);

                // It has arrived, so a second copy has no key
                Assert.IsFalse(tracker.TryPeekKey(sequence, out _));
            }
        }

        [TestMethod]
        public void APacketThatWasSkipped_KeepsItsKeyUntilItArrives()
        {
            var keys = new KeyStream(Seed);
            var tracker = NewTracker();

            tracker.Accept(2, encrypted: true);

            // Looking at a key changes nothing
            Assert.IsTrue(tracker.TryPeekKey(5, out var key));
            Assert.AreEqual(keys[5], key);
            Assert.AreEqual(2u, tracker.Highest);
            Assert.AreEqual(0, tracker.MissingCount);

            tracker.Accept(5, encrypted: true);

            Assert.AreEqual(5u, tracker.Highest);
            CollectionAssert.AreEqual(new[] { 3u, 4u }, Missing(tracker));

            Assert.IsTrue(tracker.TryPeekKey(4, out key));
            Assert.AreEqual(keys[4], key);

            tracker.Accept(4, encrypted: true);

            CollectionAssert.AreEqual(new[] { 3u }, Missing(tracker));
            Assert.IsFalse(tracker.TryPeekKey(4, out _));
            Assert.AreEqual(5u, tracker.Highest);

            Assert.IsTrue(tracker.TryPeekKey(3, out key));
            Assert.AreEqual(keys[3], key);

            tracker.Accept(3, encrypted: true);

            Assert.AreEqual(0, tracker.MissingCount);

            Assert.IsTrue(tracker.TryPeekKey(6, out key));
            Assert.AreEqual(keys[6], key);
        }

        [TestMethod]
        public void APlainPacket_ShowsThatItsSequenceIsStillToCome()
        {
            var keys = new KeyStream(Seed);
            var tracker = NewTracker();

            tracker.Accept(2, encrypted: true);

            // The sender has used the sequences up to 4, and this packet is none of them
            tracker.Accept(4, encrypted: false);

            Assert.AreEqual(4u, tracker.Highest);
            CollectionAssert.AreEqual(new[] { 3u, 4u }, Missing(tracker));

            // The same again changes nothing
            tracker.Accept(4, encrypted: false);

            CollectionAssert.AreEqual(new[] { 3u, 4u }, Missing(tracker));

            Assert.IsTrue(tracker.TryPeekKey(4, out var key));
            Assert.AreEqual(keys[4], key);

            tracker.Accept(4, encrypted: true);

            CollectionAssert.AreEqual(new[] { 3u }, Missing(tracker));
        }

        [TestMethod]
        public void APacketThatIsForgotten_IsNoLongerWaitedFor()
        {
            var tracker = NewTracker();

            tracker.Accept(6, encrypted: true);

            CollectionAssert.AreEqual(new[] { 2u, 3u, 4u, 5u }, Missing(tracker));

            tracker.Forget(3);
            tracker.Forget(3);
            tracker.Forget(9);

            CollectionAssert.AreEqual(new[] { 2u, 4u, 5u }, Missing(tracker));
            Assert.IsFalse(tracker.TryPeekKey(3, out _));

            // The lowest come first when not all of them fit
            var two = new uint[2];

            Assert.AreEqual(2, tracker.CopyMissing(two));
            CollectionAssert.AreEqual(new[] { 2u, 4u }, two);
        }

        /// <summary>
        /// Packets that arrive early, late, twice or never, against a plain model of what the tracker has to know.
        /// </summary>
        [TestMethod]
        public void PacketsInAnyOrder_MatchTheModel()
        {
            var random = new Random(4186);
            var keys = new KeyStream(Seed);
            var tracker = NewTracker();

            var highest = 1u;
            var missing = new SortedSet<uint>();
            var late = 0;
            var copies = 0;

            for (var i = 0; i < 100000; i++)
            {
                uint sequence;

                var kind = random.Next(20);

                if (kind == 0)
                    sequence = highest + (uint)random.Next(2, 8);
                else if (kind <= 3 && missing.Count > 0)
                    sequence = missing.ElementAt(random.Next(Math.Min(missing.Count, 4)));
                else if (kind == 4)
                    sequence = (uint)random.Next(2, (int)highest + 1);
                else
                    sequence = highest + 1;

                var encrypted = random.Next(10) != 0;
                var newer = sequence > highest;

                if (encrypted)
                {
                    var expected = newer || missing.Contains(sequence);

                    Assert.AreEqual(expected, tracker.TryPeekKey(sequence, out var key), $"Round {i}, sequence {sequence}");

                    if (!expected)
                    {
                        copies++;
                        continue;
                    }

                    Assert.AreEqual(keys[sequence], key, $"Round {i}, sequence {sequence}");

                    if (!newer)
                        late++;
                }

                tracker.Accept(sequence, encrypted);

                if (newer)
                {
                    for (var skipped = highest + 1; skipped < sequence; skipped++)
                        missing.Add(skipped);

                    if (!encrypted)
                        missing.Add(sequence);

                    highest = sequence;
                }
                else if (encrypted)
                    missing.Remove(sequence);

                // Now and then the sender says that it can't send one again
                if (missing.Count > 0 && random.Next(50) == 0)
                {
                    var forgotten = missing.ElementAt(random.Next(missing.Count));

                    tracker.Forget(forgotten);
                    missing.Remove(forgotten);
                }

                Assert.AreEqual(highest, tracker.Highest, $"Round {i}");
                Assert.AreEqual(missing.Count, tracker.MissingCount, $"Round {i}");

                if (i % 100 == 0)
                    CollectionAssert.AreEqual(missing.ToArray(), Missing(tracker), $"Round {i}");
            }

            // The comparison is worth something only when every kind is well represented
            Assert.IsGreaterThan(1000, late);
            Assert.IsGreaterThan(1000, copies);
        }

        [TestMethod]
        public void APacketOutOfReach_ChangesNothing()
        {
            var keys = new KeyStream(Seed);
            var tracker = new InboundSequenceTracker(Seed, maxSequenceGap: 100, maxMissing: 150);

            tracker.Accept(2, encrypted: true);

            // 100 past the highest is taken, 101 is not
            Assert.IsFalse(tracker.IsOutOfReach(102, encrypted: true));
            Assert.IsTrue(tracker.IsOutOfReach(103, encrypted: true));
            Assert.IsTrue(tracker.IsOutOfReach(0x80000001, encrypted: true));
            Assert.IsTrue(tracker.IsOutOfReach(0x80000001, encrypted: false));

            Assert.IsFalse(tracker.TryPeekKey(103, out _));

            tracker.Accept(103, encrypted: true);
            tracker.Accept(0x80000001, encrypted: false);

            Assert.AreEqual(2u, tracker.Highest);
            Assert.AreEqual(0, tracker.MissingCount);

            // 99 missing, and then no packet that would make them more than 150
            tracker.Accept(102, encrypted: true);

            Assert.AreEqual(99, tracker.MissingCount);

            Assert.IsFalse(tracker.IsOutOfReach(154, encrypted: true));
            Assert.IsTrue(tracker.IsOutOfReach(155, encrypted: true));
            Assert.IsTrue(tracker.IsOutOfReach(154, encrypted: false));

            tracker.Accept(155, encrypted: true);

            Assert.AreEqual(102u, tracker.Highest);

            // The packets that are missing are in reach whatever their number
            Assert.IsFalse(tracker.IsOutOfReach(3, encrypted: true));
            Assert.IsTrue(tracker.TryPeekKey(3, out var key));
            Assert.AreEqual(keys[3], key);

            // And the keys are still those of the sequences
            Assert.IsTrue(tracker.TryPeekKey(154, out key));
            Assert.AreEqual(keys[154], key);
        }

        private static InboundSequenceTracker NewTracker()
        {
            return new InboundSequenceTracker(Seed, InboundSequenceTracker.RetailMaxSequenceGap, InboundSequenceTracker.RetailMaxMissing);
        }

        private static uint[] Missing(InboundSequenceTracker tracker)
        {
            var sequences = new uint[tracker.MissingCount];

            Assert.AreEqual(sequences.Length, tracker.CopyMissing(sequences));

            return sequences;
        }
    }
}
