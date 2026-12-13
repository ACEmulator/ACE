using System;
using System.Buffers.Binary;

using ACE.Common.Cryptography;
using ACE.Server.Network.GameMessages;

namespace ACE.Server.Network
{
    /// <summary>
    /// Where NetworkSession.SendBundle stands in one message: which of its fragments have gone into packets.<para />
    /// It follows MessageFragment step for step, as a value that writes each fragment straight into the bytes of a packet.
    /// </summary>
    internal struct FragmentCursor
    {
        private readonly GameMessage message;
        private readonly uint sequence;
        private readonly ushort count;
        private readonly int dataLength;
        private ushort index;

        public int DataRemaining { get; private set; }

        public readonly int NextSize
        {
            get
            {
                var dataSize = DataRemaining;

                if (dataSize > PacketFragment.MaxFragmentDataSize)
                    dataSize = PacketFragment.MaxFragmentDataSize;

                return PacketFragmentHeader.HeaderSize + dataSize;
            }
        }

        /// <summary>
        /// For a message of an exact multiple of MaxFragmentDataSize this is the size of a fragment without data, and the tail is a full fragment.<para />
        /// SendBundle then adds the tail to a packet that has no room for it. That is how it has always been sent, and it is kept.
        /// </summary>
        public readonly int TailSize => PacketFragmentHeader.HeaderSize + (dataLength % PacketFragment.MaxFragmentDataSize);

        public bool TailSent { get; private set; }

        public FragmentCursor(GameMessage message, uint sequence)
        {
            this.message = message;
            this.sequence = sequence;

            dataLength = (int)message.Data.Length;
            DataRemaining = dataLength;
            count = (ushort)(Math.Ceiling((double)dataLength / PacketFragment.MaxFragmentDataSize));
            index = 0;

            TailSent = count == 1;
        }

        /// <summary>
        /// Writes the last fragment of the message to the start of buffer, and adds its hashes to payloadChecksum
        /// </summary>
        /// <returns>The size of the fragment</returns>
        public int WriteTailFragment(Span<byte> buffer, ref uint payloadChecksum)
        {
            var tailIndex = (ushort)(count - 1);
            TailSent = true;

            return WriteFragment(tailIndex, buffer, ref payloadChecksum);
        }

        /// <summary>
        /// Writes the next fragment of the message to the start of buffer, and adds its hashes to payloadChecksum
        /// </summary>
        /// <returns>The size of the fragment</returns>
        public int WriteNextFragment(Span<byte> buffer, ref uint payloadChecksum)
        {
            return WriteFragment(index++, buffer, ref payloadChecksum);
        }

        private int WriteFragment(ushort index, Span<byte> buffer, ref uint payloadChecksum)
        {
            if (index >= count)
                throw new ArgumentOutOfRangeException("index", index, "Passed index is greater then computed count");

            var position = index * PacketFragment.MaxFragmentDataSize;

            if (position > dataLength)
                throw new ArgumentOutOfRangeException("index", index, "Passed index computes to invalid position size");

            if (DataRemaining <= 0)
                throw new InvalidOperationException("There is no data remaining");

            var dataToSend = dataLength - position;

            if (dataToSend > PacketFragment.MaxFragmentDataSize)
                dataToSend = PacketFragment.MaxFragmentDataSize;

            if (DataRemaining < dataToSend)
                throw new InvalidOperationException("More data to send then data remaining!");

            var header = buffer.Slice(0, PacketFragmentHeader.HeaderSize);

            BinaryPrimitives.WriteUInt32LittleEndian(header, sequence);
            BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4), 0x80000000);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(8), count);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(10), (ushort)(PacketFragmentHeader.HeaderSize + dataToSend));
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(12), index);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(14), (ushort)message.Group);

            // Copy dataToSend bytes starting at position directly from the message's buffer.
            // The same GameMessage is often queued to several sessions (see EnqueueBroadcast), and sessions send in parallel,
            // so the shared MemoryStream's Position must not be used here: one session's Seek would move another session's Read.
            var data = buffer.Slice(PacketFragmentHeader.HeaderSize, dataToSend);

            new ReadOnlySpan<byte>(message.Data.GetBuffer(), position, dataToSend).CopyTo(data);

            payloadChecksum += Hash32.Calculate(header, PacketFragmentHeader.HeaderSize) + Hash32.Calculate(data, dataToSend);

            DataRemaining -= dataToSend;

            return PacketFragmentHeader.HeaderSize + dataToSend;
        }
    }
}
