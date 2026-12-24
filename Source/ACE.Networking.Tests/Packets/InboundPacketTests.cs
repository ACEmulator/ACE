using System;
using System.Buffers.Binary;
using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Common.Cryptography;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// The datagrams here are put together byte by byte, without <see cref="PacketWriter"/>, so that the reader is checked on its own.
    /// </summary>
    [TestClass]
    public class InboundPacketTests
    {
        private const PacketHeaderFlags EveryFlagWithoutLogin = WireFormat.KnownFlags &
            ~(PacketHeaderFlags.Retransmission | PacketHeaderFlags.EncryptedChecksum | PacketHeaderFlags.LoginRequest | PacketHeaderFlags.NetErrorDisconnect);

        [TestMethod]
        public void ReadsEveryOptionalHeaderAndTheFragments()
        {
            var logonServerAddr = Sequence(0x10, WireFormat.LogonServerAddrSize);
            var referral = Sequence(0x30, WireFormat.ReferralSize);
            var connectRequest = Sequence(0x60, WireFormat.ConnectRequestSize);

            var parts = new List<byte[]>
            {
                Join(BitConverter.GetBytes(0x18u), BitConverter.GetBytes(7u)),                                      // ServerSwitch
                logonServerAddr,
                referral,
                Join(BitConverter.GetBytes(2u), BitConverter.GetBytes(100u), BitConverter.GetBytes(0xFFFFFFF0u)),   // RequestRetransmit
                Join(BitConverter.GetBytes(1u), BitConverter.GetBytes(55u)),                                        // RejectRetransmit
                BitConverter.GetBytes(1234u),                                                                       // AckSequence
                BitConverter.GetBytes(0x1122334455667788ul),                                                        // WorldLoginRequest
                connectRequest,
                BitConverter.GetBytes(0x8877665544332211ul),                                                        // ConnectResponse
                Join(BitConverter.GetBytes(0x0Au), BitConverter.GetBytes(0x0Bu)),                                   // NetError
                Join(BitConverter.GetBytes(0x0Cu), BitConverter.GetBytes(0x0Du)),                                   // CICMDCommand
                BitConverter.GetBytes(5678.25d),                                                                    // TimeSync
                BitConverter.GetBytes(9.5f),                                                                        // EchoRequest
                Join(BitConverter.GetBytes(3.25f), BitConverter.GetBytes(0.75f)),                                   // EchoResponse
                Join(BitConverter.GetBytes(4321u), BitConverter.GetBytes((ushort)77)),                              // Flow
                FragmentHeader(sequence: 100, id: 0x80000000, count: 3, dataLength: 5, index: 2, queue: 9),
                new byte[] { 1, 2, 3, 4, 5 },
                FragmentHeader(sequence: 101, id: 0x12345678, count: 1, dataLength: 0, index: 0, queue: 4),
                Array.Empty<byte>(),
            };

            var datagram = Datagram(EveryFlagWithoutLogin, Join(parts.ToArray()));

            Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet));

            Assert.AreEqual(0x01020304u, packet.Sequence);
            Assert.AreEqual(EveryFlagWithoutLogin, packet.Flags);
            Assert.AreEqual(0xA1A2A3A4u, packet.Checksum);
            Assert.AreEqual((ushort)0x0506, packet.Id);
            Assert.AreEqual((ushort)0x0708, packet.Time);
            Assert.AreEqual((ushort)(datagram.Length - WireFormat.HeaderSize), packet.Size);
            Assert.AreEqual((ushort)0x090A, packet.Iteration);

            Assert.AreEqual(0x18u, packet.ServerSwitchSequence);
            Assert.AreEqual(7u, packet.ServerSwitchType);
            CollectionAssert.AreEqual(logonServerAddr, packet.LogonServerAddr.ToArray());
            CollectionAssert.AreEqual(referral, packet.Referral.ToArray());
            CollectionAssert.AreEqual(new[] { 100u, 0xFFFFFFF0u }, PacketRebuilder.ToArray(packet.RetransmitRequest));
            CollectionAssert.AreEqual(new[] { 55u }, PacketRebuilder.ToArray(packet.RetransmitReject));
            Assert.AreEqual(1234u, packet.AckSequence);
            Assert.AreEqual(0, packet.LoginRequest.Length);
            Assert.AreEqual(0x1122334455667788ul, packet.WorldLoginRequest);
            CollectionAssert.AreEqual(connectRequest, packet.ConnectRequest.ToArray());
            Assert.AreEqual(0x8877665544332211ul, packet.ConnectResponse);
            Assert.AreEqual(0x0Au, packet.NetErrorStringId);
            Assert.AreEqual(0x0Bu, packet.NetErrorTableId);
            Assert.AreEqual(0x0Cu, packet.Command);
            Assert.AreEqual(0x0Du, packet.CommandParameter);
            Assert.AreEqual(5678.25d, packet.TimeSync);
            Assert.AreEqual(9.5f, packet.EchoRequestTime);
            Assert.AreEqual(3.25f, packet.EchoResponseTime);
            Assert.AreEqual(0.75f, packet.EchoResponseHoldingTime);
            Assert.AreEqual(4321u, packet.FlowBytes);
            Assert.AreEqual((ushort)77, packet.FlowInterval);

            var fragments = packet.GetFragments();

            Assert.IsTrue(fragments.MoveNext());
            Assert.AreEqual(100u, fragments.Current.Sequence);
            Assert.AreEqual(0x80000000u, fragments.Current.Id);
            Assert.AreEqual((ushort)3, fragments.Current.Count);
            Assert.AreEqual((ushort)2, fragments.Current.Index);
            Assert.AreEqual((ushort)9, fragments.Current.Queue);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, fragments.Current.Data.ToArray());

            Assert.IsTrue(fragments.MoveNext());
            Assert.AreEqual(101u, fragments.Current.Sequence);
            Assert.AreEqual(0x12345678u, fragments.Current.Id);
            Assert.AreEqual((ushort)1, fragments.Current.Count);
            Assert.AreEqual((ushort)0, fragments.Current.Index);
            Assert.AreEqual((ushort)4, fragments.Current.Queue);
            Assert.AreEqual(0, fragments.Current.Data.Length);

            Assert.IsFalse(fragments.MoveNext());

            // Each optional header, each fragment header and each fragment's data is summed on its own
            var payloadChecksum = 0u;

            foreach (var part in parts)
                payloadChecksum += Hash32.Calculate(part, 0, part.Length);

            Assert.AreEqual(payloadChecksum, packet.PayloadChecksum);

            var header = datagram.AsSpan(0, WireFormat.HeaderSize).ToArray();
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), 0xBADD70DD);

            Assert.AreEqual(Hash32.Calculate(header, 0, header.Length), packet.HeaderChecksum);
        }

        [TestMethod]
        public void JudgesThePlainChecksumAndGivesTheKeyOfAnEncryptedOne()
        {
            var datagram = Datagram(PacketHeaderFlags.AckSequence, BitConverter.GetBytes(1234u));

            Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet));
            Assert.IsFalse(packet.IsPlainChecksumValid);

            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(8), packet.HeaderChecksum + packet.PayloadChecksum);

            Assert.IsTrue(InboundPacket.TryParse(datagram, out packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);

            const uint key = 0xCAFEF00D;

            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(8), packet.HeaderChecksum + (packet.PayloadChecksum ^ key));

            Assert.IsTrue(InboundPacket.TryParse(datagram, out packet));
            Assert.IsFalse(packet.IsPlainChecksumValid);
            Assert.AreEqual(key, packet.ChecksumKey);
        }

        [TestMethod]
        public void ReadsANetErrorDisconnect()
        {
            var datagram = Datagram(PacketHeaderFlags.NetErrorDisconnect, Join(BitConverter.GetBytes(0x21u), BitConverter.GetBytes(0x22u)));

            Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet));
            Assert.AreEqual(0x21u, packet.NetErrorDisconnectStringId);
            Assert.AreEqual(0x22u, packet.NetErrorDisconnectTableId);
        }

        [TestMethod]
        public void TheLoginRequestTakesTheRestOfThePacket()
        {
            var login = Sequence(1, 99);
            var datagram = Datagram(PacketHeaderFlags.LoginRequest, login);

            Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet));
            CollectionAssert.AreEqual(login, packet.LoginRequest.ToArray());
            Assert.AreEqual(Hash32.Calculate(login, 0, login.Length), packet.PayloadChecksum);

            // So a header behind it has nothing left to read
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.LoginRequest | PacketHeaderFlags.TimeSync, login), out _));
        }

        [TestMethod]
        public void TakesAPacketWithoutPayload()
        {
            Assert.IsTrue(InboundPacket.TryParse(Datagram(PacketHeaderFlags.None, Array.Empty<byte>()), out var packet));
            Assert.AreEqual(0u, packet.PayloadChecksum);

            Assert.IsTrue(InboundPacket.TryParse(Datagram(PacketHeaderFlags.Disconnect, Array.Empty<byte>()), out packet));
            Assert.IsTrue(packet.Has(PacketHeaderFlags.Disconnect));

        }

        [TestMethod]
        public void RejectsTheFragmentsFlagWithoutAFragment()
        {
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, Array.Empty<byte>()), out _));
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments | PacketHeaderFlags.AckSequence, new byte[WireFormat.AckSequenceSize]), out _));
        }

        [TestMethod]
        public void RejectsADatagramWhoseSizeIsNotTheSizeInItsHeader()
        {
            var datagram = Datagram(PacketHeaderFlags.AckSequence, BitConverter.GetBytes(1234u));

            Assert.IsFalse(InboundPacket.TryParse(Array.Empty<byte>(), out _));
            Assert.IsFalse(InboundPacket.TryParse(datagram.AsSpan(0, WireFormat.HeaderSize - 1), out _));

            // The datagram ends before its payload does
            Assert.IsFalse(InboundPacket.TryParse(datagram.AsSpan(0, datagram.Length - 1), out _));

            // Bytes behind the payload
            Assert.IsFalse(InboundPacket.TryParse(Join(datagram, new byte[1]), out _));
        }

        [TestMethod]
        public void RejectsAFlagThatNobodySends()
        {
            for (var bit = 0; bit < 32; bit++)
            {
                var flag = (PacketHeaderFlags)(1u << bit);

                if ((flag & WireFormat.KnownFlags) != 0)
                    continue;

                Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, Array.Empty<byte>()), out _), $"Flag 0x{(uint)flag:X8}");
            }
        }

        [TestMethod]
        [DataRow(PacketHeaderFlags.ServerSwitch, WireFormat.ServerSwitchSize)]
        [DataRow(PacketHeaderFlags.LogonServerAddr, WireFormat.LogonServerAddrSize)]
        [DataRow(PacketHeaderFlags.Referral, WireFormat.ReferralSize)]
        [DataRow(PacketHeaderFlags.AckSequence, WireFormat.AckSequenceSize)]
        [DataRow(PacketHeaderFlags.WorldLoginRequest, WireFormat.WorldLoginRequestSize)]
        [DataRow(PacketHeaderFlags.ConnectRequest, WireFormat.ConnectRequestSize)]
        [DataRow(PacketHeaderFlags.ConnectResponse, WireFormat.ConnectResponseSize)]
        [DataRow(PacketHeaderFlags.NetError, WireFormat.NetErrorSize)]
        [DataRow(PacketHeaderFlags.NetErrorDisconnect, WireFormat.NetErrorSize)]
        [DataRow(PacketHeaderFlags.CICMDCommand, WireFormat.CICMDCommandSize)]
        [DataRow(PacketHeaderFlags.TimeSync, WireFormat.TimeSyncSize)]
        [DataRow(PacketHeaderFlags.EchoRequest, WireFormat.EchoRequestSize)]
        [DataRow(PacketHeaderFlags.EchoResponse, WireFormat.EchoResponseSize)]
        [DataRow(PacketHeaderFlags.Flow, WireFormat.FlowSize)]
        public void RejectsAnOptionalHeaderOfTheWrongSize(PacketHeaderFlags flag, int size)
        {
            Assert.IsTrue(InboundPacket.TryParse(Datagram(flag, new byte[size]), out _));

            Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, new byte[size - 1]), out _));
            Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, new byte[size + 1]), out _));
        }

        [TestMethod]
        [DataRow(PacketHeaderFlags.RequestRetransmit)]
        [DataRow(PacketHeaderFlags.RejectRetransmit)]
        public void RejectsASequenceListThatIsNotAllThere(PacketHeaderFlags flag)
        {
            Assert.IsTrue(InboundPacket.TryParse(Datagram(flag, BitConverter.GetBytes(0u)), out var packet));
            Assert.AreEqual(0, packet.RetransmitRequest.Count);
            Assert.AreEqual(0, packet.RetransmitReject.Count);

            Assert.IsTrue(InboundPacket.TryParse(Datagram(flag, Join(BitConverter.GetBytes(2u), new byte[8])), out _));

            // No count
            Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, new byte[3]), out _));

            // A count of 3 with 2 sequence numbers, and with 2 and a part of the third
            Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, Join(BitConverter.GetBytes(3u), new byte[8])), out _));
            Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, Join(BitConverter.GetBytes(3u), new byte[11])), out _));

            // Counts whose size in bytes doesn't fit in 32 bits
            Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, Join(BitConverter.GetBytes(0x40000000u), new byte[8])), out _));
            Assert.IsFalse(InboundPacket.TryParse(Datagram(flag, Join(BitConverter.GetBytes(0xFFFFFFFFu), new byte[8])), out _));
        }

        [TestMethod]
        public void RejectsFragmentsWhoseSizesDoNotAddUp()
        {
            var header = FragmentHeader(sequence: 100, id: 0, count: 1, dataLength: 5, index: 0, queue: 9);

            Assert.IsTrue(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, Join(header, new byte[5])), out _));

            // The packet ends before the fragment does, and behind it
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, Join(header, new byte[4])), out _));
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, Join(header, new byte[6])), out _));

            // A part of a fragment header
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, new byte[WireFormat.FragmentHeaderSize - 1]), out _));

            // A size under that of the header: retail takes 0x10 to 0x1D0
            var tooSmall = FragmentHeader(sequence: 100, id: 0, count: 1, dataLength: -1, index: 0, queue: 9);
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, Join(tooSmall, new byte[16])), out _));

            var largest = FragmentHeader(sequence: 100, id: 0, count: 1, dataLength: WireFormat.MaxFragmentDataSize, index: 0, queue: 9);
            Assert.IsTrue(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, Join(largest, new byte[WireFormat.MaxFragmentDataSize])), out _));

            var tooLarge = FragmentHeader(sequence: 100, id: 0, count: 1, dataLength: WireFormat.MaxFragmentDataSize + 1, index: 0, queue: 9);
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.BlobFragments, Join(tooLarge, new byte[WireFormat.MaxFragmentDataSize + 1])), out _));
        }

        [TestMethod]
        public void RejectsBytesThatNoFlagAccountsFor()
        {
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.None, new byte[1]), out _));
            Assert.IsFalse(InboundPacket.TryParse(Datagram(PacketHeaderFlags.AckSequence, new byte[WireFormat.AckSequenceSize + WireFormat.FragmentHeaderSize]), out _));
        }

        /// <summary>
        /// Whatever arrives, the reader says yes or no. A packet that it takes can be walked to its end, and written again as it was.
        /// </summary>
        [TestMethod]
        public void DamagedPackets_AreTakenOrRejectedWithoutAFault()
        {
            var random = new Random(7719);
            var buffer = new byte[1024];
            var taken = 0;

            const int rounds = 200000;

            for (var i = 0; i < rounds; i++)
            {
                var length = Damaged(random, buffer);
                var datagram = buffer.AsSpan(0, length);

                if (!InboundPacket.TryParse(datagram, out var packet))
                    continue;

                taken++;

                var fragmentBytes = 0;

                foreach (var fragment in packet.GetFragments())
                    fragmentBytes += WireFormat.FragmentHeaderSize + fragment.Data.Length;

                Assert.AreEqual(packet.Fragments.Length, fragmentBytes);

                if (!PacketRebuilder.CanRebuild(packet))
                    continue;

                var rebuilt = PacketRebuilder.Rebuild(packet);

                // A plain checksum that the damage made wrong is not written again
                if (!packet.Has(PacketHeaderFlags.EncryptedChecksum))
                    datagram.Slice(8, 4).CopyTo(rebuilt.AsSpan(8));

                Assert.AreEqual(Convert.ToHexStringLower(datagram), Convert.ToHexStringLower(rebuilt), $"Round {i}, flags {packet.Flags}");
            }

            // The check is worth something only when both kinds are well represented
            Assert.IsGreaterThan(rounds / 5, taken);
            Assert.IsLessThan(rounds * 4 / 5, taken);
        }

        /// <summary>
        /// Writes a valid packet and then, most of the time, damages it. Returns the length of the datagram.
        /// </summary>
        private static int Damaged(Random random, byte[] buffer)
        {
            var length = RandomPackets.Write(random, buffer, out _);

            switch (random.Next(8))
            {
                case 0:
                    // Undamaged
                    break;

                case 1:
                    // Cut short, with the size in the header to match
                    length = random.Next(length + 1);

                    if (length >= WireFormat.HeaderSize)
                        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(16), (ushort)(length - WireFormat.HeaderSize));
                    break;

                case 2:
                    // Other flags
                    BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(4), BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(4)) ^ (1u << random.Next(32)));
                    break;

                case 3:
                    // Noise, with a header that could be one
                    length = random.Next(WireFormat.HeaderSize, 600);
                    random.NextBytes(buffer.AsSpan(0, length));
                    BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(4), (uint)WireFormat.KnownFlags & (1u << random.Next(32) | 1u << random.Next(32)));
                    BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(16), (ushort)(length - WireFormat.HeaderSize));
                    break;

                default:
                    // Any one byte changed
                    if (length > 0)
                        buffer[random.Next(length)] ^= (byte)(1 << random.Next(8));
                    break;
            }

            return length;
        }

        /// <summary>
        /// A datagram with a fixed header in front of the payload. Its checksum is not a valid one.
        /// </summary>
        private static byte[] Datagram(PacketHeaderFlags flags, byte[] payload)
        {
            var datagram = new byte[WireFormat.HeaderSize + payload.Length];

            BinaryPrimitives.WriteUInt32LittleEndian(datagram, 0x01020304);
            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(4), (uint)flags);
            BinaryPrimitives.WriteUInt32LittleEndian(datagram.AsSpan(8), 0xA1A2A3A4);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(12), 0x0506);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(14), 0x0708);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(16), (ushort)payload.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(datagram.AsSpan(18), 0x090A);

            payload.CopyTo(datagram, WireFormat.HeaderSize);

            return datagram;
        }

        private static byte[] FragmentHeader(uint sequence, uint id, ushort count, int dataLength, ushort index, ushort queue)
        {
            var header = new byte[WireFormat.FragmentHeaderSize];

            BinaryPrimitives.WriteUInt32LittleEndian(header, sequence);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), id);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(8), count);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(10), (ushort)(WireFormat.FragmentHeaderSize + dataLength));
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(12), index);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(14), queue);

            return header;
        }

        private static byte[] Sequence(byte first, int length)
        {
            var bytes = new byte[length];

            for (var i = 0; i < length; i++)
                bytes[i] = (byte)(first + i);

            return bytes;
        }

        private static byte[] Join(params byte[][] parts)
        {
            var joined = new List<byte>();

            foreach (var part in parts)
                joined.AddRange(part);

            return joined.ToArray();
        }
    }
}
