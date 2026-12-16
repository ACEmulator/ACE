using System;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Common.Connection
{
    /// <summary>
    /// The sequenced packets that the other side has not acknowledged yet, kept so that they can be sent again on request.<para />
    /// Their bytes sit one behind the other in one buffer that is used in a circle, so keeping a packet takes no memory from the heap once the buffer has its size.<para />
    /// Not thread-safe: calls must not overlap.<para />
    /// retail: SentPacketStore
    /// </summary>
    public sealed class SentPacketStore
    {
        private const int InitialBytes = 4096;
        private const int InitialPackets = 16;

        /// <summary>
        /// How long a buffer has to be too large before it is given up. Given up after each burst, it would be allocated again for the next one.
        /// </summary>
        private const double SpareRoomSeconds = 30;

        private struct Entry
        {
            public int Offset;
            public int Length;
            public double Time;
        }

        private readonly int maxBytes;
        private readonly int retainedBytes;

        /// <summary>
        /// A circle of entries. Its length is a power of two.
        /// </summary>
        private Entry[] entries = new Entry[InitialPackets];

        private int firstEntry;

        private byte[] bytes;

        /// <summary>
        /// Where the next packet goes
        /// </summary>
        private int tail;

        /// <summary>
        /// The most that was kept at a time since <see cref="peakSince"/>
        /// </summary>
        private int peakBytes;

        private int peakCount;
        private double peakSince;

        /// <param name="maxBytes">The most bytes that are kept. A packet that would go over that takes the place of the oldest ones.</param>
        /// <param name="retainedBytes">
        /// A buffer larger than this, left by a burst, is given up once the packets have fitted twice into a smaller one for half a minute.
        /// </param>
        public SentPacketStore(int maxBytes, int retainedBytes)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(maxBytes, WireFormat.MaxDatagramSize);
            ArgumentOutOfRangeException.ThrowIfNegative(retainedBytes);

            this.maxBytes = maxBytes;
            this.retainedBytes = retainedBytes;
        }

        public int Count { get; private set; }

        /// <summary>
        /// The size of the buffer
        /// </summary>
        public int Capacity => bytes?.Length ?? 0;

        /// <summary>
        /// The bytes of the packets that are kept
        /// </summary>
        public int Bytes { get; private set; }

        /// <summary>
        /// The sequence of the oldest packet that is kept, when there is one
        /// </summary>
        public uint Oldest { get; private set; }

        /// <summary>
        /// Keeps a packet. Packets are added in the order of their sequences, with none left out.
        /// </summary>
        /// <param name="time">When it was sent, for <see cref="RemoveOlderThan"/></param>
        public void Add(uint sequence, ReadOnlySpan<byte> datagram, double time)
        {
            if (Count > 0 && sequence != Oldest + (uint)Count)
                throw new ArgumentException($"Packet {sequence} can't follow packet {Oldest + (uint)Count - 1}.", nameof(sequence));

            if (datagram.Length < WireFormat.HeaderSize || datagram.Length > WireFormat.MaxDatagramSize)
                throw new ArgumentException("That is not a packet.", nameof(datagram));

            while (Bytes > maxBytes - datagram.Length)
                RemoveOldest();

            if (Count == 0)
            {
                Oldest = sequence;
                tail = 0;
            }

            var offset = FindRoom(datagram.Length);

            datagram.CopyTo(bytes.AsSpan(offset));
            tail = offset + datagram.Length;

            if (Count == entries.Length)
                GrowEntries();

            entries[(firstEntry + Count) & (entries.Length - 1)] = new Entry { Offset = offset, Length = datagram.Length, Time = time };

            Count++;
            Bytes += datagram.Length;

            if (Bytes > peakBytes)
                peakBytes = Bytes;

            if (Count > peakCount)
                peakCount = Count;
        }

        /// <summary>
        /// Gives a packet as it was added.<para />
        /// It is valid until the next call that adds or removes packets.
        /// </summary>
        public bool TryGet(uint sequence, out ReadOnlySpan<byte> datagram, out double time)
        {
            var index = sequence - Oldest;

            if (index >= (uint)Count)
            {
                datagram = default;
                time = 0;

                return false;
            }

            ref var entry = ref entries[(firstEntry + (int)index) & (entries.Length - 1)];

            datagram = new ReadOnlySpan<byte>(bytes, entry.Offset, entry.Length);
            time = entry.Time;

            return true;
        }

        /// <summary>
        /// Removes every packet older than <paramref name="highestReceived"/>. The packet with that sequence itself is kept.<para />
        /// retail: SentPacketStore::Flush
        /// </summary>
        /// <param name="now">On the clock of the times that the packets are added with</param>
        public void Acknowledge(uint highestReceived, double now)
        {
            while (Count > 0 && WireFormat.IsNewer(highestReceived, Oldest))
                RemoveOldest();

            GiveUpSpareRoom(now);
        }

        /// <summary>
        /// Removes every packet that was sent before <paramref name="time"/>.
        /// </summary>
        public void RemoveOlderThan(double time)
        {
            while (Count > 0 && entries[firstEntry].Time < time)
                RemoveOldest();
        }

        /// <summary>
        /// Removes every packet, and gives up a buffer larger than the retained size.
        /// </summary>
        public void Clear()
        {
            Count = 0;
            Bytes = 0;
            firstEntry = 0;
            tail = 0;
            peakBytes = 0;
            peakCount = 0;

            if (bytes != null && bytes.Length > retainedBytes)
            {
                bytes = null;
                entries = new Entry[InitialPackets];
            }
        }

        private void RemoveOldest()
        {
            Bytes -= entries[firstEntry].Length;
            Count--;
            Oldest++;

            firstEntry = (firstEntry + 1) & (entries.Length - 1);
        }

        /// <summary>
        /// Finds a place for a packet's bytes in one piece, and makes the buffer larger when there is none.
        /// </summary>
        private int FindRoom(int length)
        {
            if (bytes == null)
                bytes = new byte[Math.Max(InitialBytes, length)];

            if (Count == 0)
                return 0;

            var first = entries[firstEntry].Offset;

            // The packets lie from the first one up to the tail, or from the first one to the end and then from the start up to the tail
            if (tail > first)
            {
                if (length <= bytes.Length - tail)
                    return tail;

                if (length <= first)
                    return 0;
            }
            else if (length <= first - tail)
                return tail;

            GrowBytes(length);

            return tail;
        }

        private void GrowBytes(int length)
        {
            var size = bytes.Length * 2;

            while (size < Bytes + length)
                size *= 2;

            MoveBytes(size);
        }

        private void GrowEntries()
        {
            MoveEntries(entries.Length * 2);
        }

        /// <summary>
        /// Every half minute: when the buffer is larger than the retained size, and the packets of that time would have fitted twice into a smaller one,
        /// they move to the smallest such buffer, of the retained size at the least.
        /// </summary>
        private void GiveUpSpareRoom(double now)
        {
            if (bytes == null || bytes.Length <= retainedBytes || now - peakSince < SpareRoomSeconds)
                return;

            var size = Math.Max(retainedBytes, InitialBytes);

            while (size < peakBytes * 2)
                size *= 2;

            var packets = InitialPackets;

            while (packets < peakCount * 2)
                packets *= 2;

            peakBytes = Bytes;
            peakCount = Count;
            peakSince = now;

            if (size >= bytes.Length)
                return;

            MoveBytes(size);

            if (packets < entries.Length)
                MoveEntries(packets);
        }

        /// <summary>
        /// Moves the packets to another buffer, where they lie from the start.
        /// </summary>
        private void MoveBytes(int size)
        {
            var moved = new byte[size];
            var offset = 0;

            for (var i = 0; i < Count; i++)
            {
                ref var entry = ref entries[(firstEntry + i) & (entries.Length - 1)];

                bytes.AsSpan(entry.Offset, entry.Length).CopyTo(moved.AsSpan(offset));

                entry.Offset = offset;
                offset += entry.Length;
            }

            bytes = moved;
            tail = offset;
        }

        /// <param name="length">A power of two</param>
        private void MoveEntries(int length)
        {
            var moved = new Entry[length];

            for (var i = 0; i < Count; i++)
                moved[i] = entries[(firstEntry + i) & (entries.Length - 1)];

            entries = moved;
            firstEntry = 0;
        }
    }
}
