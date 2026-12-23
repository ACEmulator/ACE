using System;
using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Server;

namespace ACE.Networking.Tests.Server
{
    [TestClass]
    public class InboundMessageOrdererTests
    {
        [TestMethod]
        public void MessagesInOrder_AreHandedOnAtOnce()
        {
            var orderer = new InboundMessageOrderer(maxHeldBytes: 1000, maxHeldMessages: 100);

            for (var sequence = 1u; sequence < 100; sequence++)
            {
                Assert.AreEqual(MessageOrder.Next, orderer.Offer(sequence, Message(sequence, 20)));
                Assert.AreEqual(sequence, orderer.LastSequence);
                Assert.IsFalse(orderer.TryTakeNext(out _));
                Assert.AreEqual(0, orderer.HeldCount);
            }
        }

        [TestMethod]
        public void AMessageThatCameEarly_WaitsForItsTurn()
        {
            var orderer = new InboundMessageOrderer(maxHeldBytes: 1000, maxHeldMessages: 100);

            Assert.AreEqual(MessageOrder.Next, orderer.Offer(1, Message(1, 20)));

            Assert.AreEqual(MessageOrder.Held, orderer.Offer(4, Message(4, 40)));
            Assert.AreEqual(MessageOrder.Held, orderer.Offer(3, Message(3, 30)));

            Assert.AreEqual(1u, orderer.LastSequence);
            Assert.AreEqual(2, orderer.HeldCount);
            Assert.AreEqual(70, orderer.HeldBytes);
            Assert.IsFalse(orderer.TryTakeNext(out _));

            Assert.AreEqual(MessageOrder.Next, orderer.Offer(2, Message(2, 20)));

            Assert.IsTrue(orderer.TryTakeNext(out var message));
            Assert.IsTrue(message.SequenceEqual(Message(3, 30)));

            Assert.IsTrue(orderer.TryTakeNext(out message));
            Assert.IsTrue(message.SequenceEqual(Message(4, 40)));

            Assert.IsFalse(orderer.TryTakeNext(out _));
            Assert.AreEqual(4u, orderer.LastSequence);
            Assert.AreEqual(0, orderer.HeldCount);
            Assert.AreEqual(0, orderer.HeldBytes);
        }

        [TestMethod]
        public void AMessageThatComesAgain_IsIgnored()
        {
            var orderer = new InboundMessageOrderer(maxHeldBytes: 1000, maxHeldMessages: 100);

            // Messages are numbered from 1
            Assert.AreEqual(MessageOrder.Ignored, orderer.Offer(0, Message(0, 20)));

            Assert.AreEqual(MessageOrder.Next, orderer.Offer(1, Message(1, 20)));
            Assert.AreEqual(MessageOrder.Ignored, orderer.Offer(1, Message(1, 20)));

            Assert.AreEqual(MessageOrder.Held, orderer.Offer(3, Message(3, 30)));
            Assert.AreEqual(MessageOrder.Ignored, orderer.Offer(3, Message(3, 30)));
            Assert.AreEqual(1, orderer.HeldCount);
            Assert.AreEqual(30, orderer.HeldBytes);
        }

        [TestMethod]
        public void AMessageThatThereIsNoRoomToHold_IsNotKept()
        {
            var orderer = new InboundMessageOrderer(maxHeldBytes: 100, maxHeldMessages: 100);

            Assert.AreEqual(MessageOrder.Held, orderer.Offer(3, Message(3, 60)));
            Assert.AreEqual(MessageOrder.OverLimit, orderer.Offer(4, Message(4, 41)));
            Assert.AreEqual(MessageOrder.Held, orderer.Offer(5, Message(5, 40)));
            Assert.AreEqual(100, orderer.HeldBytes);

            // The next message is never held, whatever its size
            Assert.AreEqual(MessageOrder.Next, orderer.Offer(1, Message(1, 500)));

            orderer.Clear();

            Assert.AreEqual(0, orderer.HeldCount);
            Assert.AreEqual(0, orderer.HeldBytes);
            Assert.AreEqual(MessageOrder.Next, orderer.Offer(2, Message(2, 20)));
            Assert.IsFalse(orderer.TryTakeNext(out _));
        }

        [TestMethod]
        public void EmptyMessages_AreLimitedByTheirNumber()
        {
            var orderer = new InboundMessageOrderer(maxHeldBytes: 1000, maxHeldMessages: 3);

            for (var sequence = 2u; sequence < 5; sequence++)
                Assert.AreEqual(MessageOrder.Held, orderer.Offer(sequence, default));

            Assert.AreEqual(MessageOrder.OverLimit, orderer.Offer(5, default));
            Assert.AreEqual(3, orderer.HeldCount);
            Assert.AreEqual(0, orderer.HeldBytes);

            Assert.AreEqual(MessageOrder.Next, orderer.Offer(1, default));

            while (orderer.TryTakeNext(out _))
            {
            }

            Assert.AreEqual(4u, orderer.LastSequence);
            Assert.AreEqual(MessageOrder.Held, orderer.Offer(6, default));
        }

        /// <summary>
        /// Messages that arrive early, late and twice come out once each, in the order of their numbers, with the bytes they came with.
        /// </summary>
        [TestMethod]
        public void MessagesInAnyOrder_ComeOutInOrder()
        {
            var random = new Random(2026);
            var orderer = new InboundMessageOrderer(maxHeldBytes: int.MaxValue, maxHeldMessages: 100);

            const uint count = 20000;

            // Each number where it would arrive in order, then moved a little, and some of them sent twice
            var arrivals = new List<uint>();

            for (var sequence = 1u; sequence <= count; sequence++)
            {
                arrivals.Add(sequence);

                if (random.Next(10) == 0)
                    arrivals.Add(sequence);
            }

            for (var i = 0; i < arrivals.Count; i++)
            {
                var j = Math.Min(arrivals.Count - 1, i + random.Next(random.Next(4) == 0 ? 30 : 2));

                (arrivals[i], arrivals[j]) = (arrivals[j], arrivals[i]);
            }

            var expected = 1u;
            var held = 0;

            foreach (var sequence in arrivals)
            {
                var result = orderer.Offer(sequence, Message(sequence, 4 + (int)(sequence % 700)));

                if (result == MessageOrder.Held)
                    held++;

                if (result != MessageOrder.Next)
                    continue;

                Assert.AreEqual(expected++, sequence);

                while (orderer.TryTakeNext(out var message))
                {
                    Assert.IsTrue(message.SequenceEqual(Message(expected, 4 + (int)(expected % 700))), $"Message {expected}");

                    expected++;
                }

                Assert.AreEqual(expected - 1, orderer.LastSequence);
            }

            Assert.AreEqual(count + 1, expected);
            Assert.AreEqual(0, orderer.HeldCount);
            Assert.AreEqual(0, orderer.HeldBytes);

            // The comparison is worth something only when many of them had to wait
            Assert.IsGreaterThan(1000, held);
        }

        [TestMethod]
        public void HoldingAMessage_AllocatesNothingOnceItsBufferExists()
        {
            var orderer = new InboundMessageOrderer(maxHeldBytes: 1000, maxHeldMessages: 100);
            var early = Message(2, 300);
            var next = Message(1, 20);

            var sequence = 1u;

            // A few before the measurement: a buffer goes back to the pool only with the call after it
            for (var i = 0; i < 3; i++)
                Assert.AreEqual(300, HoldAndTake(orderer, ref sequence, next, early));

            var before = GC.GetAllocatedBytesForCurrentThread();
            var length = 0;

            for (var i = 0; i < 1000; i++)
                length += HoldAndTake(orderer, ref sequence, next, early);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
            Assert.AreEqual(300000, length);
        }

        private static int HoldAndTake(InboundMessageOrderer orderer, ref uint sequence, byte[] next, byte[] early)
        {
            if (orderer.Offer(sequence + 1, early) != MessageOrder.Held || orderer.Offer(sequence, next) != MessageOrder.Next)
                return 0;

            sequence += 2;

            return orderer.TryTakeNext(out var message) ? message.Length : 0;
        }

        private static byte[] Message(uint sequence, int length)
        {
            var message = new byte[length];

            for (var i = 0; i < length; i++)
                message[i] = (byte)(sequence * 31 + i);

            return message;
        }
    }
}
