using System;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// Writes valid packets with a random choice of optional headers and fragments.
    /// </summary>
    internal static class RandomPackets
    {
        /// <summary>
        /// Writes a packet to buffer and returns its length.
        /// </summary>
        /// <param name="key">The key of the packet's checksum, or null when it isn't encrypted</param>
        public static int Write(Random random, byte[] buffer, out uint? key)
        {
            var writer = new PacketWriter(buffer);

            key = random.Next(2) == 0 ? (uint)random.NextInt64(1L << 32) : null;

            // The login header takes the rest of its packet
            if (random.Next(40) == 0)
            {
                writer.WriteLoginRequest(Bytes(random, random.Next(writer.Remaining + 1)));

                return Finish(random, ref writer, key);
            }

            if (Chosen(random))
                writer.WriteServerSwitch((uint)random.Next(), (uint)random.Next());

            if (Chosen(random))
                writer.WriteReferral(Bytes(random, WireFormat.ReferralSize));

            if (Chosen(random))
                writer.WriteRetransmitRequest(Sequences(random, random.Next(6)));

            if (Chosen(random))
                writer.WriteRetransmitReject(Sequences(random, random.Next(4)));

            if (Chosen(random))
                writer.WriteAck((uint)random.Next());

            if (Chosen(random))
                writer.WriteDisconnect();

            if (Chosen(random))
                writer.WriteWorldLoginRequest((ulong)random.NextInt64());

            if (Chosen(random))
                writer.WriteConnectRequest(Bytes(random, WireFormat.ConnectRequestSize));

            if (Chosen(random))
                writer.WriteConnectResponse((ulong)random.NextInt64());

            if (Chosen(random))
                writer.WriteNetError((uint)random.Next(), (uint)random.Next());

            if (Chosen(random))
                writer.WriteNetErrorDisconnect((uint)random.Next(), (uint)random.Next());

            if (Chosen(random))
                writer.WriteCommand((uint)random.Next(), (uint)random.Next());

            if (Chosen(random))
                writer.WriteTimeSync(random.NextDouble() * 1e9);

            if (Chosen(random))
                writer.WriteEchoRequest(random.NextSingle() * 1000);

            if (Chosen(random))
                writer.WriteEchoResponse(random.NextSingle() * 1000, random.NextSingle());

            if (Chosen(random))
                writer.WriteFlow((uint)random.Next(), (ushort)random.Next(ushort.MaxValue + 1));

            for (var fragments = random.Next(5); fragments > 0 && writer.Remaining >= WireFormat.FragmentHeaderSize; fragments--)
            {
                var room = Math.Min(writer.Remaining - WireFormat.FragmentHeaderSize, WireFormat.MaxFragmentDataSize);

                // Now and then a fragment that takes all the room there is
                var size = random.Next(8) == 0 ? room : random.Next(Math.Min(room, 60) + 1);

                var count = (ushort)random.Next(1, 20);

                writer.WriteFragment((uint)random.Next(), (uint)random.Next(), count, (ushort)random.Next(count), (ushort)random.Next(1, 11), Bytes(random, size));
            }

            return Finish(random, ref writer, key);
        }

        private static int Finish(Random random, ref PacketWriter writer, uint? key)
        {
            return writer.Finish((uint)random.Next(), (ushort)random.Next(ushort.MaxValue + 1), (ushort)random.Next(ushort.MaxValue + 1),
                (ushort)random.Next(ushort.MaxValue + 1), key, retransmission: random.Next(8) == 0);
        }

        private static bool Chosen(Random random)
        {
            return random.Next(4) == 0;
        }

        private static byte[] Bytes(Random random, int length)
        {
            var bytes = new byte[length];
            random.NextBytes(bytes);

            return bytes;
        }

        private static uint[] Sequences(Random random, int count)
        {
            var sequences = new uint[count];

            for (var i = 0; i < count; i++)
                sequences[i] = (uint)random.Next();

            return sequences;
        }
    }
}
