using System;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.Networking.Common.GameMessages;

namespace ACE.Networking.Common
{
    public class MessageFragment
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static readonly ILogger packetLog = LogManager.GetLogger("Packets");

        public GameMessage Message { get; private set; }

        public uint Sequence { get; set; }

        public ushort Index { get; set; }

        public ushort Count { get; set; }

        public int DataLength => (int)Message.Data.Length;

        public int DataRemaining { get; private set; }

        public int NextSize
        {
            get
            {
                var dataSize = DataRemaining;
                if (dataSize > PacketFragment.MaxFragmentDataSize)
                    dataSize = PacketFragment.MaxFragmentDataSize;
                return PacketFragmentHeader.HeaderSize + dataSize;
            }
        }

        public int TailSize => PacketFragmentHeader.HeaderSize + (DataLength % PacketFragment.MaxFragmentDataSize);

        public bool TailSent { get; private set; }

        public MessageFragment(GameMessage message, uint sequence)
        {
            Message = message;
            DataRemaining = DataLength;
            Sequence = sequence;
            Count = (ushort)(Math.Ceiling((double)DataLength / PacketFragment.MaxFragmentDataSize));
            Index = 0;
            if (Count == 1)
                TailSent = true;
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("Sequence {Sequence}, count {Count}, DataRemaining {DataRemaining}", sequence, Count, DataRemaining);
        }

        public ServerPacketFragment GetTailFragment()
        {
            var index = (ushort)(Count - 1);
            TailSent = true;
            return CreateServerFragment(index);
        }

        public ServerPacketFragment GetNextFragment()
        {
            return CreateServerFragment(Index++);
        }

        private ServerPacketFragment CreateServerFragment(ushort index)
        {
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("Creating ServerFragment for index {Index}", index);
            if (index >= Count)
                throw new ArgumentOutOfRangeException("index", index, "Passed index is greater then computed count");

            var position = index * PacketFragment.MaxFragmentDataSize;
            if (position > DataLength)
                throw new ArgumentOutOfRangeException("index", index, "Passed index computes to invalid position size");

            if (DataRemaining <= 0)
                throw new InvalidOperationException("There is no data remaining");

            var dataToSend = DataLength - position;
            if (dataToSend > PacketFragment.MaxFragmentDataSize)
                dataToSend = PacketFragment.MaxFragmentDataSize;

            if (DataRemaining < dataToSend)
                throw new InvalidOperationException("More data to send then data remaining!");

            // Copy dataToSend bytes starting at position directly from the message's buffer.
            // The same GameMessage is often queued to several sessions (see EnqueueBroadcast), and sessions send in parallel,
            // so the shared MemoryStream's Position must not be used here: one session's Seek would move another session's Read.
            byte[] data = new byte[dataToSend];
            Buffer.BlockCopy(Message.Data.GetBuffer(), position, data, 0, dataToSend);

            // Build ServerPacketFragment structure
            ServerPacketFragment fragment = new ServerPacketFragment(data);
            fragment.Header.Sequence = Sequence;
            fragment.Header.Id = 0x80000000;
            fragment.Header.Count = Count;
            fragment.Header.Index = index;
            fragment.Header.Queue = (ushort)Message.Group;

            DataRemaining -= dataToSend;
            if (packetLog.IsEnabled(LogLevel.Debug))
                packetLog.LogDebug("Done creating ServerFragment for index {Index}. After reading {DataToSend} DataRemaining {DataRemaining}", index, dataToSend, DataRemaining);
            return fragment;
        }
    }
}
