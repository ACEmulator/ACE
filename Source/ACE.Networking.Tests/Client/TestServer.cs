using System;
using System.Collections.Generic;

using ACE.Networking.Common.Packets;
using ACE.Networking.Tests.Packets;
using ACE.Networking.Tests.Server;

namespace ACE.Networking.Tests.Client
{
    /// <summary>
    /// A server for the tests: it builds the packets of a server, with the keys of its seed.
    /// </summary>
    internal sealed class TestServer
    {
        public const ushort ServerId = 0x0B;
        public const ushort ClientNetId = 0x51;
        public const ulong Cookie = 0x1122334455667788;
        public const double StartTime = 536068983.5;
        public const uint ServerSeed = 0x540D82BA;
        public const uint ClientSeed = 0x34A75CAF;

        private readonly byte[] buffer = new byte[WireFormat.MaxDatagramSize];
        private readonly KeyStream keys = new KeyStream(ServerSeed);
        private readonly Dictionary<uint, byte[]> sent = new Dictionary<uint, byte[]>();

        public ushort Iteration = 2;

        /// <summary>
        /// The time in the header of the packets. While it is zero, the client reports no flow.
        /// </summary>
        public ushort Interval;

        public uint HighestSequenceSent = 1;

        public byte[] ConnectRequest()
        {
            var request = new ConnectRequestHeader
            {
                ServerTime = StartTime,
                Cookie = Cookie,
                NetId = ClientNetId,
                ServerSeed = ServerSeed,
                ClientSeed = ClientSeed
            };

            Span<byte> bytes = stackalloc byte[WireFormat.ConnectRequestSize];

            request.Write(bytes);

            var writer = new PacketWriter(buffer);

            writer.WriteConnectRequest(bytes);

            return buffer.AsSpan(0, writer.Finish(sequence: 0, ServerId, Interval, Iteration)).ToArray();
        }

        /// <summary>
        /// A packet with the next sequence and its key.
        /// </summary>
        public byte[] Send(BuildPacket build)
        {
            var writer = new PacketWriter(buffer);

            build(ref writer);

            var sequence = ++HighestSequenceSent;
            var datagram = buffer.AsSpan(0, writer.Finish(sequence, ServerId, Interval, Iteration, keys[sequence])).ToArray();

            sent.Add(sequence, datagram);

            return datagram;
        }

        /// <summary>
        /// A packet with a plain checksum, which repeats the last sequence used.
        /// </summary>
        public byte[] SendPlain(BuildPacket build)
        {
            var writer = new PacketWriter(buffer);

            build(ref writer);

            return buffer.AsSpan(0, writer.Finish(HighestSequenceSent, ServerId, Interval, Iteration)).ToArray();
        }

        /// <summary>
        /// A packet with one whole message, as ACE marks its messages.
        /// </summary>
        public byte[] SendMessage(uint sequence, ushort queue, byte[] message)
        {
            return Send((ref PacketWriter writer) => writer.WriteFragment(sequence, 0x80000000, count: 1, index: 0, queue, message));
        }

        /// <summary>
        /// A packet with one fragment of a message.
        /// </summary>
        public byte[] SendFragment(uint sequence, ushort count, ushort index, ushort queue, byte[] data)
        {
            return Send((ref PacketWriter writer) => writer.WriteFragment(sequence, 0x80000000, count, index, queue, data));
        }

        public byte[] Resend(uint sequence)
        {
            var again = (byte[])sent[sequence].Clone();

            PacketWriter.SetRetransmission(again);

            return again;
        }
    }
}
