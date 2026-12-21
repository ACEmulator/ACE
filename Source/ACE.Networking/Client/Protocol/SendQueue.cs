using System;

namespace ACE.Networking.Client.Protocol
{
    /// <summary>
    /// The messages waiting to be sent, taken in the order in which the retail client takes them.<para />
    /// Retail keeps them in a heap by priority, and gives every message the same priority.
    /// A heap doesn't keep the order of equal entries, so messages queued together don't leave in the order in which they were queued:
    /// of four, the first leaves first, and then the fourth, the third and the second.<para />
    /// The heap is copied here step for step, because that order shows on the wire: it is the order of the fragments in a packet.<para />
    /// retail: PQueueArray::Insert, PQueueArray::RemoveMin, PQueueArray::_Heapify, ClientFlowQueue::Enqueue
    /// </summary>
    public sealed class SendQueue<T>
    {
        private struct Node
        {
            public uint Priority;
            public T Item;
        }

        // The entries are at 1 to count, as retail's are
        private Node[] nodes = new Node[8];

        public int Count { get; private set; }

        public void Insert(uint priority, T item)
        {
            Count++;

            if (Count == nodes.Length)
                Array.Resize(ref nodes, nodes.Length * 2);

            // The new entry rises past the entries with a higher priority number, and stops at one that is equal
            var index = Count;

            while (index > 1 && nodes[index >> 1].Priority > priority)
            {
                nodes[index] = nodes[index >> 1];
                index >>= 1;
            }

            nodes[index] = new Node { Priority = priority, Item = item };
        }

        public bool TryRemoveMin(out T item)
        {
            if (Count == 0)
            {
                item = default;

                return false;
            }

            item = nodes[1].Item;

            // The last entry takes the top's place, then sinks below any entry with a lower priority number
            nodes[1] = nodes[Count];
            nodes[Count] = default;
            Count--;

            var index = 1;

            while (true)
            {
                var left = index * 2;
                var right = left + 1;
                var lowest = index;

                if (left <= Count && nodes[left].Priority < nodes[lowest].Priority)
                    lowest = left;

                if (right <= Count && nodes[right].Priority < nodes[lowest].Priority)
                    lowest = right;

                if (lowest == index)
                    break;

                (nodes[index], nodes[lowest]) = (nodes[lowest], nodes[index]);

                index = lowest;
            }

            return true;
        }
    }
}
