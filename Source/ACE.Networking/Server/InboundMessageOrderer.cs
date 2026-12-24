using System;
using System.Buffers;
using System.Collections.Generic;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Server
{
    /// <summary>
    /// Hands a client's messages on in the order in which the client numbered them, each one once.<para />
    /// A client numbers its messages from 1, with one counter for all of them, and a server that is the only one the client talks to gets every number.
    /// Packets are handled as they arrive, so a message can be complete before an earlier one is.<para />
    /// Not thread-safe: calls must not overlap.
    /// </summary>
    public sealed class InboundMessageOrderer
    {
        private struct HeldMessage
        {
            /// <summary>
            /// From the pool
            /// </summary>
            public byte[] Buffer;

            public int Length;
        }

        private readonly int maxHeldBytes;
        private readonly int maxHeldMessages;

        private readonly Dictionary<uint, HeldMessage> held = new Dictionary<uint, HeldMessage>();

        /// <summary>
        /// The buffer of the message that the last call of TryTakeNext gave out. It goes back to the pool with the next call.
        /// </summary>
        private byte[] taken;

        /// <param name="maxHeldBytes">The most bytes that the messages being held may have together</param>
        /// <param name="maxHeldMessages">The most messages that may be held</param>
        public InboundMessageOrderer(int maxHeldBytes, int maxHeldMessages)
        {
            this.maxHeldBytes = maxHeldBytes;
            this.maxHeldMessages = maxHeldMessages;
        }

        /// <summary>
        /// The number of the last message that was handed on
        /// </summary>
        public uint LastSequence { get; private set; }

        public int HeldCount => held.Count;

        public int HeldBytes { get; private set; }

        /// <summary>
        /// Takes a complete message, and says what to do with it.
        /// </summary>
        public MessageOrder Offer(uint sequence, ReadOnlySpan<byte> message)
        {
            ReleaseTaken();

            if (!WireFormat.IsNewer(sequence, LastSequence))
                return MessageOrder.Ignored;

            if (sequence == LastSequence + 1)
            {
                LastSequence = sequence;

                return MessageOrder.Next;
            }

            if (held.ContainsKey(sequence))
                return MessageOrder.Ignored;

            if (message.Length > maxHeldBytes - HeldBytes || held.Count >= maxHeldMessages)
                return MessageOrder.OverLimit;

            var buffer = ArrayPool<byte>.Shared.Rent(message.Length);

            message.CopyTo(buffer);

            held.Add(sequence, new HeldMessage { Buffer = buffer, Length = message.Length });
            HeldBytes += message.Length;

            return MessageOrder.Held;
        }

        /// <summary>
        /// Gives the message that follows the last one handed on, when it is being held.<para />
        /// The message is valid until the next call of this orderer.
        /// </summary>
        public bool TryTakeNext(out ReadOnlySpan<byte> message)
        {
            ReleaseTaken();

            if (!held.Remove(LastSequence + 1, out var next))
            {
                message = default;

                return false;
            }

            LastSequence++;
            HeldBytes -= next.Length;

            taken = next.Buffer;
            message = new ReadOnlySpan<byte>(next.Buffer, 0, next.Length);

            return true;
        }

        /// <summary>
        /// Gives every buffer back to the pool, for a connection that has ended. A message from <see cref="TryTakeNext"/> is no longer valid.
        /// </summary>
        public void Clear()
        {
            ReleaseTaken();

            foreach (var message in held.Values)
                ArrayPool<byte>.Shared.Return(message.Buffer);

            held.Clear();
            HeldBytes = 0;
        }

        private void ReleaseTaken()
        {
            if (taken == null)
                return;

            ArrayPool<byte>.Shared.Return(taken);
            taken = null;
        }
    }
}
