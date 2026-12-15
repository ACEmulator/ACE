using System;
using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Connection;

namespace ACE.Networking.Tests.Connection
{
    [TestClass]
    public class OutboundMessageQueueTests
    {
        [TestMethod]
        public void Messages_ComeOutInTheOrderInWhichTheyWereAdded()
        {
            var queue = new OutboundMessageQueue(retainedBytes: 65536);

            Assert.IsFalse(queue.TryPeek(out _, out _));

            for (var i = 1; i <= 50; i++)
                queue.Enqueue((ushort)(i % 11), Message(i, i * 13));

            Assert.AreEqual(50, queue.Count);

            for (var i = 1; i <= 50; i++)
            {
                Assert.IsTrue(queue.TryPeek(out var group, out var message));
                Assert.AreEqual(i % 11, group);
                Assert.IsTrue(message.SequenceEqual(Message(i, i * 13)), $"Message {i}");

                queue.Dequeue();
            }

            Assert.AreEqual(0, queue.Count);
            Assert.IsFalse(queue.TryPeek(out _, out _));
            Assert.ThrowsExactly<InvalidOperationException>(() => queue.Dequeue());
        }

        [TestMethod]
        public void AMessage_IsCopied()
        {
            var queue = new OutboundMessageQueue(retainedBytes: 65536);
            var message = Message(1, 100);

            // The same buffer, changed between the two, as for one message that goes to two connections' queues
            queue.Enqueue(3, message);
            message[0]++;
            queue.Enqueue(4, message);

            Assert.IsTrue(queue.TryPeek(out _, out var first));
            Assert.IsTrue(first.SequenceEqual(Message(1, 100)));
        }

        [TestMethod]
        public void MessagesThatCanNotBeSent_AreRefused()
        {
            var queue = new OutboundMessageQueue(retainedBytes: 65536);

            Assert.ThrowsExactly<ArgumentException>(() => queue.Enqueue(3, ReadOnlySpan<byte>.Empty));
            Assert.ThrowsExactly<ArgumentException>(() => queue.Enqueue(3, new byte[OutboundMessageQueue.MaxMessageLength + 1]));
            Assert.AreEqual(0, queue.Count);
        }

        [TestMethod]
        public void MessagesAddedAndTakenInTurns_StayAsTheyWere()
        {
            var random = new Random(5);
            var queue = new OutboundMessageQueue(retainedBytes: 65536);
            var model = new Queue<(ushort Group, byte[] Message)>();

            for (var step = 0; step < 100000; step++)
            {
                var adding = (step / 2000) % 2 == 0 ? 55 : 40;

                if (random.Next(100) < adding)
                {
                    var message = Message(step, random.Next(20) == 0 ? random.Next(1, 6000) : random.Next(1, 300));
                    var group = (ushort)random.Next(1, 11);

                    queue.Enqueue(group, message);
                    model.Enqueue((group, message));
                }
                else if (model.Count > 0)
                {
                    var expected = model.Dequeue();

                    Assert.IsTrue(queue.TryPeek(out var group, out var message), $"Step {step}");
                    Assert.AreEqual(expected.Group, group, $"Step {step}");
                    Assert.IsTrue(message.SequenceEqual(expected.Message), $"Step {step}");

                    queue.Dequeue();
                }

                Assert.AreEqual(model.Count, queue.Count, $"Step {step}");
            }
        }

        [TestMethod]
        public void TheBufferOfABurst_IsGivenUp()
        {
            var queue = new OutboundMessageQueue(retainedBytes: 4096);

            for (var i = 0; i < 10; i++)
                queue.Enqueue(3, Message(i, 100));

            for (var i = 0; i < 10; i++)
                queue.Dequeue();

            var usual = queue.Capacity;

            Assert.IsGreaterThan(0, usual);
            Assert.IsLessThanOrEqualTo(4096, usual);

            for (var i = 0; i < 100; i++)
                queue.Enqueue(3, Message(i, 1000));

            Assert.IsGreaterThan(100000, queue.Capacity);

            for (var i = 0; i < 100; i++)
                queue.Dequeue();

            Assert.AreEqual(0, queue.Capacity);
        }

        [TestMethod]
        public void QueueingMessages_AllocatesNothingOnceTheBufferHasItsSize()
        {
            var queue = new OutboundMessageQueue(retainedBytes: 65536);
            var message = Message(1, 150);

            var length = Cycle(queue, message);

            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var i = 0; i < 1000; i++)
                length += Cycle(queue, message);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
            Assert.AreEqual(1001 * 20 * 150, length);
        }

        private static int Cycle(OutboundMessageQueue queue, byte[] message)
        {
            for (var i = 0; i < 20; i++)
                queue.Enqueue(9, message);

            var length = 0;

            while (queue.TryPeek(out _, out var waiting))
            {
                length += waiting.Length;

                queue.Dequeue();
            }

            return length;
        }

        private static byte[] Message(int number, int length)
        {
            var message = new byte[length];

            for (var i = 0; i < length; i++)
                message[i] = (byte)(number * 7 + i);

            return message;
        }
    }
}
