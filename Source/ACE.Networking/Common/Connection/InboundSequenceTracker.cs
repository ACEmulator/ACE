using System;
using System.Collections.Generic;

using ACE.Common.Cryptography;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Common.Connection
{
    /// <summary>
    /// Which packets of one direction of a connection have arrived, and the checksum key of each one that has not.<para />
    /// The sender takes one key from its generator for each new packet sequence, in order.
    /// So the key of a packet that is missing has to be kept until that packet shows up.<para />
    /// Not thread-safe: calls must not overlap.<para />
    /// retail: SharedNet::ProcessNewSeqNum, SharedNet::ProcessNewestSeqNum, ReceiverData::AddNakked
    /// </summary>
    public sealed class InboundSequenceTracker
    {
        private struct MissingPacket
        {
            public uint Sequence;
            public uint Key;
        }

        /// <summary>
        /// retail: SharedNet::SeqIDSanityCheck
        /// </summary>
        public const int RetailMaxSequenceGap = 0x7FFF;

        /// <summary>
        /// retail: SharedNet::SeqIDSanityCheck
        /// </summary>
        public const int RetailMaxMissing = 40000;

        private readonly int maxSequenceGap;
        private readonly int maxMissing;

        private readonly ISAAC keys;

        /// <summary>
        /// Keys already taken from the generator for the sequences after <see cref="Highest"/>, nearest first
        /// </summary>
        private readonly List<uint> upcoming = new List<uint>();

        /// <summary>
        /// In the order of their sequences
        /// </summary>
        private readonly List<MissingPacket> missing = new List<MissingPacket>();

        /// <param name="seed">The seed of the sender's keys, from the connect request</param>
        /// <param name="maxSequenceGap">How far past <see cref="Highest"/> a packet may be</param>
        /// <param name="maxMissing">How many packets may be missing at a time</param>
        public InboundSequenceTracker(uint seed, int maxSequenceGap, int maxMissing)
        {
            keys = new ISAAC(BitConverter.GetBytes(seed));

            this.maxSequenceGap = maxSequenceGap;
            this.maxMissing = maxMissing;
        }

        /// <summary>
        /// The highest packet sequence received.<para />
        /// retail: ReceiverData::Init starts it at 1, so the first sequenced packet is number 2
        /// </summary>
        public uint Highest { get; private set; } = 1;

        public int MissingCount => missing.Count;

        /// <summary>
        /// Whether a packet is so far past <see cref="Highest"/>, or would leave so many missing, that it is not taken.
        /// A key is worked out for each sequence on the way, so without this one packet could ask for any amount of work and memory.
        /// </summary>
        public bool IsOutOfReach(uint sequence, bool encrypted)
        {
            if (!WireFormat.IsNewer(sequence, Highest))
                return false;

            var ahead = sequence - Highest;

            return ahead > (uint)maxSequenceGap || missing.Count + (encrypted ? ahead - 1 : ahead) > (uint)maxMissing;
        }

        /// <summary>
        /// Finds the key that an encrypted packet must have been signed with, without changing anything.<para />
        /// Returns false for a packet that has arrived already, and for one that is out of reach.
        /// </summary>
        public bool TryPeekKey(uint sequence, out uint key)
        {
            if (!WireFormat.IsNewer(sequence, Highest))
            {
                var index = IndexOfMissing(sequence);

                key = index < 0 ? 0 : missing[index].Key;

                return index >= 0;
            }

            if (IsOutOfReach(sequence, encrypted: true))
            {
                key = 0;

                return false;
            }

            var ahead = (int)(sequence - Highest);

            GenerateUpcoming(ahead);

            key = upcoming[ahead - 1];

            return true;
        }

        /// <summary>
        /// Records a packet whose checksum has been verified. The sequences that it skipped become missing.<para />
        /// A packet with a plain checksum carries the last sequence that its sender used without being that packet, so that sequence becomes missing too.<para />
        /// A packet that is out of reach changes nothing.
        /// </summary>
        public void Accept(uint sequence, bool encrypted)
        {
            if (!WireFormat.IsNewer(sequence, Highest))
            {
                if (encrypted)
                    Forget(sequence);

                return;
            }

            if (IsOutOfReach(sequence, encrypted))
                return;

            var ahead = (int)(sequence - Highest);
            var nowMissing = encrypted ? ahead - 1 : ahead;

            GenerateUpcoming(ahead);

            for (var i = 0; i < nowMissing; i++)
                missing.Add(new MissingPacket { Sequence = Highest + 1 + (uint)i, Key = upcoming[i] });

            // An encrypted packet used its key. A plain one left the key of its sequence with the missing entry.
            upcoming.RemoveRange(0, ahead);

            Highest = sequence;
        }

        /// <summary>
        /// Stops waiting for a packet, as when the sender says that it can't send it again.<para />
        /// retail: SharedNet::HandleEmptyAck
        /// </summary>
        public void Forget(uint sequence)
        {
            var index = IndexOfMissing(sequence);

            if (index >= 0)
                missing.RemoveAt(index);
        }

        /// <summary>
        /// Copies the lowest missing sequences, and returns how many.<para />
        /// retail: ReceiverData::GetNaks
        /// </summary>
        public int CopyMissing(Span<uint> destination)
        {
            var count = Math.Min(missing.Count, destination.Length);

            for (var i = 0; i < count; i++)
                destination[i] = missing[i].Sequence;

            return count;
        }

        private void GenerateUpcoming(int count)
        {
            while (upcoming.Count < count)
                upcoming.Add(keys.Next());
        }

        private int IndexOfMissing(uint sequence)
        {
            if (missing.Count == 0)
                return -1;

            // The entries are in the order of their distance from the first, which holds across a wraparound as well
            var first = missing[0].Sequence;
            var offset = sequence - first;

            var low = 0;
            var high = missing.Count - 1;

            while (low <= high)
            {
                var middle = (low + high) / 2;
                var middleOffset = missing[middle].Sequence - first;

                if (middleOffset == offset)
                    return middle;

                if (middleOffset < offset)
                    low = middle + 1;
                else
                    high = middle - 1;
            }

            return -1;
        }
    }
}
