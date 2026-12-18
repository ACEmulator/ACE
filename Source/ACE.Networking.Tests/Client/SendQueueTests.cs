using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Client;
using ACE.Networking.Client.Protocol;

namespace ACE.Networking.Tests.Client
{
    [TestClass]
    public class SendQueueTests
    {
        /// <summary>
        /// retail: the first queued leaves first, and then the rest, newest first
        /// </summary>
        [TestMethod]
        [DataRow(1, "1")]
        [DataRow(2, "1 2")]
        [DataRow(3, "1 3 2")]
        [DataRow(4, "1 4 3 2")]
        [DataRow(7, "1 7 6 5 4 3 2")]
        public void MessagesOfOnePriority_LeaveFirstThenNewestFirst(int count, string expected)
        {
            var queue = new SendQueue<int>();

            for (var i = 1; i <= count; i++)
                queue.Insert(5, i);

            Assert.AreEqual(expected, string.Join(" ", Drain(queue)));
        }

        [TestMethod]
        public void ALowerPriorityNumber_LeavesFirst()
        {
            var queue = new SendQueue<string>();

            queue.Insert(5, "a");
            queue.Insert(9, "late");
            queue.Insert(1, "first");
            queue.Insert(5, "b");

            var order = Drain(queue);

            Assert.AreEqual("first", order[0]);
            Assert.AreEqual("late", order[3]);
        }

        [TestMethod]
        public void TheQueueGrows_AndGivesBackEverything()
        {
            var queue = new SendQueue<int>();

            for (var i = 0; i < 1000; i++)
                queue.Insert((uint)(i % 7), i);

            Assert.AreEqual(1000, queue.Count);

            var order = Drain(queue);

            Assert.HasCount(1000, order);
            Assert.HasCount(1000, new HashSet<int>(order));

            // By priority, whatever the order inside one
            for (var i = 1; i < order.Count; i++)
                Assert.IsLessThanOrEqualTo(order[i] % 7, order[i - 1] % 7);

            Assert.IsFalse(queue.TryRemoveMin(out _));
        }

        private static List<T> Drain<T>(SendQueue<T> queue)
        {
            var items = new List<T>();

            while (queue.TryRemoveMin(out var item))
                items.Add(item);

            return items;
        }
    }
}
