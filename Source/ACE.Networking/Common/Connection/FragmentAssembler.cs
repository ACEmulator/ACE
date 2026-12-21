using System;
using System.Buffers;
using System.Collections.Generic;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Common.Connection
{
    /// <summary>
    /// Puts received fragments back together into messages.<para />
    /// Not thread-safe: calls must not overlap.<para />
    /// retail: Indicator::AcceptFrag, NetBlob::ReceiveAddFragment
    /// </summary>
    public sealed class FragmentAssembler
    {
        private const uint EphemeralFlag = 0x80000000;

        /// <summary>
        /// For an ephemeral message, the ordering stamp is left out of the key.<para />
        /// retail: NetBlobIDUtils::GetSequenceID
        /// </summary>
        private const ulong SequenceIdMask = 0x00FF0000FFFFFFFF;

        private sealed class PartialMessage
        {
            public ulong BlobId;

            /// <summary>
            /// From the pool. Room for every fragment's data, then one byte for each fragment that says whether it has arrived.
            /// </summary>
            public byte[] Buffer;

            public int FragmentCount;
            public int ReceivedCount;
            public int Length;
        }

        private readonly int maxMessageFragments;
        private readonly int maxHeldFragments;

        private readonly Dictionary<ulong, PartialMessage> partial = new Dictionary<ulong, PartialMessage>();
        private readonly Stack<PartialMessage> unused = new Stack<PartialMessage>();

        /// <summary>
        /// The message that the last call completed. Its buffer goes back to the pool with the next call.
        /// </summary>
        private PartialMessage completed;

        /// <param name="maxMessageFragments">The most fragments that one message may have</param>
        /// <param name="maxHeldFragments">The most fragments that the messages still waiting for fragments may have together. Their buffers are taken in full when a message starts.</param>
        public FragmentAssembler(int maxMessageFragments, int maxHeldFragments)
        {
            this.maxMessageFragments = maxMessageFragments;
            this.maxHeldFragments = maxHeldFragments;
        }

        /// <summary>
        /// Messages still waiting for fragments. Like retail's, they never expire.
        /// </summary>
        public int PartialCount => partial.Count;

        /// <summary>
        /// How many fragments the messages still waiting for fragments have together
        /// </summary>
        public int HeldFragments { get; private set; }

        /// <summary>
        /// Adds one fragment.<para />
        /// When it was the last one missing, <paramref name="message"/> is the whole message.
        /// It is valid until the next call of this assembler, and no longer than the fragment itself.
        /// </summary>
        public FragmentResult Add(in InboundFragment fragment, out ReadOnlySpan<byte> message)
        {
            message = default;

            ReleaseCompleted();

            if (fragment.Count == 0 || fragment.Index >= fragment.Count)
                return FragmentResult.Ignored;

            if (fragment.Count == 1)
            {
                message = fragment.Data;

                return FragmentResult.Complete;
            }

            // Every fragment but the last is full, which is what lets each be placed by its index
            var isLast = fragment.Index == fragment.Count - 1;

            if (isLast ? fragment.Data.Length > WireFormat.MaxFragmentDataSize : fragment.Data.Length != WireFormat.MaxFragmentDataSize)
                return FragmentResult.Ignored;

            var blobId = ((ulong)fragment.Id << 32) | fragment.Sequence;
            var key = (fragment.Id & EphemeralFlag) != 0 ? blobId & SequenceIdMask : blobId;

            if (partial.TryGetValue(key, out var entry) && entry.BlobId != blobId)
            {
                // The same sequence id with another ordering stamp.
                // As decompiled, retail replaces the stored message only when the stored stamp is the newer one, and otherwise drops the fragment.
                // retail: Indicator::AcceptFrag (acclient.c:378070)
                if (!IsNewerStamp(entry.BlobId, blobId))
                    return FragmentResult.Ignored;

                partial.Remove(key);
                HeldFragments -= entry.FragmentCount;
                Release(entry);
                entry = null;
            }

            if (entry == null)
            {
                if (fragment.Count > maxMessageFragments || fragment.Count > maxHeldFragments - HeldFragments)
                    return FragmentResult.OverLimit;

                entry = unused.Count > 0 ? unused.Pop() : new PartialMessage();

                entry.BlobId = blobId;
                entry.FragmentCount = fragment.Count;
                entry.ReceivedCount = 0;
                entry.Length = 0;
                entry.Buffer = ArrayPool<byte>.Shared.Rent(fragment.Count * (WireFormat.MaxFragmentDataSize + 1));

                Arrived(entry).Clear();

                partial.Add(key, entry);
                HeldFragments += fragment.Count;
            }
            else if (entry.FragmentCount != fragment.Count)
                return FragmentResult.Ignored;

            var arrived = Arrived(entry);

            if (arrived[fragment.Index] != 0)
                return FragmentResult.Ignored;

            fragment.Data.CopyTo(entry.Buffer.AsSpan(fragment.Index * WireFormat.MaxFragmentDataSize));

            arrived[fragment.Index] = 1;
            entry.ReceivedCount++;

            if (isLast)
                entry.Length = (fragment.Count - 1) * WireFormat.MaxFragmentDataSize + fragment.Data.Length;

            if (entry.ReceivedCount != entry.FragmentCount)
                return FragmentResult.Incomplete;

            partial.Remove(key);
            HeldFragments -= entry.FragmentCount;

            completed = entry;
            message = new ReadOnlySpan<byte>(entry.Buffer, 0, entry.Length);

            return FragmentResult.Complete;
        }

        /// <summary>
        /// Gives every buffer back to the pool, for a connection that has ended. A message from <see cref="Add"/> is no longer valid.
        /// </summary>
        public void Clear()
        {
            ReleaseCompleted();

            foreach (var entry in partial.Values)
                Release(entry);

            partial.Clear();
            HeldFragments = 0;
        }

        private void ReleaseCompleted()
        {
            if (completed == null)
                return;

            Release(completed);
            completed = null;
        }

        private void Release(PartialMessage entry)
        {
            ArrayPool<byte>.Shared.Return(entry.Buffer);
            entry.Buffer = null;

            unused.Push(entry);
        }

        private static Span<byte> Arrived(PartialMessage entry)
        {
            return entry.Buffer.AsSpan(entry.FragmentCount * WireFormat.MaxFragmentDataSize, entry.FragmentCount);
        }

        /// <summary>
        /// Compares the 16-bit ordering stamps in two blob ids.<para />
        /// retail: NetBlobIDUtils::LHSNewerOrderingStamp
        /// </summary>
        private static bool IsNewerStamp(ulong left, ulong right)
        {
            return (short)((ushort)(left >> 32) - (ushort)(right >> 32)) > 0;
        }
    }
}
