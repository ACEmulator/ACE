using System;
using System.Buffers.Binary;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Common.Connection
{
    /// <summary>
    /// The messages waiting to be sent, each with the queue that it is for, in the order in which they were added.<para />
    /// A message's bytes are copied into the queue's own buffer. So the caller can use its buffer again at once, one buffer can be added to many connections,
    /// and a waiting message takes no memory from the heap once the queue's buffer has its size.<para />
    /// The buffer that a burst leaves is given up half a minute later: see <see cref="GiveUpSpareRoom"/>.<para />
    /// Not thread-safe: calls must not overlap.
    /// </summary>
    public sealed class OutboundMessageQueue
    {
        /// <summary>
        /// The longest message that fits the 16-bit fragment count
        /// </summary>
        public const int MaxMessageLength = ushort.MaxValue * WireFormat.MaxFragmentDataSize;

        private const int InitialBytes = 1024;

        /// <summary>
        /// How long a buffer has to have been too large before it is given up. Giving it up as soon as the queue is empty costs a new buffer at every burst.
        /// </summary>
        private const int SpareRoomSeconds = 30;

        // In front of each message: its length, and its queue
        private const int RecordHeaderSize = 8;

        private readonly int retainedBytes;

        private byte[] buffer;
        private int head;
        private int tail;

        // The most bytes waiting at once since the buffer's size was last looked at, and when that was
        private int peakBytes;
        private double peakSince;

        /// <param name="retainedBytes">The largest buffer that the queue keeps for good. A larger one, left by a burst, is given up half a minute later.</param>
        public OutboundMessageQueue(int retainedBytes)
        {
            this.retainedBytes = retainedBytes;
        }

        public int Count { get; private set; }

        /// <summary>
        /// The size of the buffer
        /// </summary>
        public int Capacity => buffer?.Length ?? 0;

        /// <summary>
        /// Adds a copy of a message.
        /// </summary>
        public void Enqueue(ushort queue, ReadOnlySpan<byte> message)
        {
            if (message.IsEmpty)
                throw new ArgumentException("A message can't be empty.", nameof(message));

            if (message.Length > MaxMessageLength)
                throw new ArgumentException("The message is too long to be sent in fragments.", nameof(message));

            // Records start at a multiple of 4
            var size = RecordHeaderSize + ((message.Length + 3) & ~3);

            if (buffer == null || size > buffer.Length - tail)
                MakeRoom(size);

            var record = buffer.AsSpan(tail, size);

            BinaryPrimitives.WriteInt32LittleEndian(record, message.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(record.Slice(4), queue);
            message.CopyTo(record.Slice(RecordHeaderSize));

            tail += size;
            Count++;

            if (tail - head > peakBytes)
                peakBytes = tail - head;
        }

        /// <summary>
        /// Gives the message that has waited longest, and leaves it in the queue.<para />
        /// It is valid until the next message is added, or the queue is cleared.
        /// </summary>
        public bool TryPeek(out ushort queue, out ReadOnlySpan<byte> message)
        {
            if (Count == 0)
            {
                queue = 0;
                message = default;

                return false;
            }

            var record = buffer.AsSpan(head);

            queue = BinaryPrimitives.ReadUInt16LittleEndian(record.Slice(4));
            message = record.Slice(RecordHeaderSize, BinaryPrimitives.ReadInt32LittleEndian(record));

            return true;
        }

        /// <summary>
        /// Removes the message that has waited longest.
        /// </summary>
        public void Dequeue()
        {
            if (Count == 0)
                throw new InvalidOperationException("The queue is empty.");

            head += RecordHeaderSize + ((BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(head)) + 3) & ~3);
            Count--;

            if (Count == 0)
            {
                head = 0;
                tail = 0;
            }
        }

        /// <summary>
        /// Removes every message, and gives up a buffer larger than the retained size.
        /// </summary>
        public void Clear()
        {
            Count = 0;
            head = 0;
            tail = 0;
            peakBytes = 0;

            if (buffer != null && buffer.Length > retainedBytes)
                buffer = null;
        }

        /// <summary>
        /// Gives up the buffer that a burst left. A buffer larger than the retained size is replaced when half a minute has passed since the last look,
        /// and the most that waited in that time would fit twice into a smaller one. So bursts that keep coming keep their buffer.<para />
        /// Only for an empty queue.
        /// </summary>
        public void GiveUpSpareRoom(double now)
        {
            if (Count != 0)
                throw new InvalidOperationException("The queue is not empty.");

            if (buffer == null || buffer.Length <= retainedBytes || now - peakSince < SpareRoomSeconds)
                return;

            var size = Math.Max(retainedBytes, InitialBytes);

            while (size < (long)peakBytes * 2)
                size *= 2;

            peakBytes = 0;
            peakSince = now;

            if (size < buffer.Length)
                buffer = new byte[size];
        }

        /// <summary>
        /// Moves the waiting messages to the start of the buffer, or to a larger one.
        /// </summary>
        private void MakeRoom(int size)
        {
            var used = tail - head;
            var needed = used + size;

            var target = buffer;

            if (buffer == null || needed > buffer.Length)
            {
                var length = buffer == null ? InitialBytes : buffer.Length * 2;

                while (length < needed)
                    length *= 2;

                target = new byte[length];
            }

            if (used > 0)
                buffer.AsSpan(head, used).CopyTo(target);

            buffer = target;
            head = 0;
            tail = used;
        }
    }
}
