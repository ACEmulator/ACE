using System;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    [TestClass]
    public class PacketWriterTests
    {
        [TestMethod]
        public void EveryOptionalHeaderAndTheFragments_ReadBackAsWritten()
        {
            var referral = Bytes(0x30, WireFormat.ReferralSize);
            var connectRequest = Bytes(0x60, WireFormat.ConnectRequestSize);
            var data = Bytes(1, 5);

            const uint key = 0xCAFEF00D;

            var buffer = new byte[WireFormat.MaxDatagramSize];
            var writer = new PacketWriter(buffer);

            writer.WriteServerSwitch(0x18, 7);
            writer.WriteReferral(referral);
            writer.WriteRetransmitRequest(new[] { 100u, 0xFFFFFFF0u });
            writer.WriteRetransmitReject(new[] { 55u });
            writer.WriteAck(1234);
            writer.WriteDisconnect();
            writer.WriteWorldLoginRequest(0x1122334455667788);
            writer.WriteConnectRequest(connectRequest);
            writer.WriteConnectResponse(0x8877665544332211);
            writer.WriteNetError(0x0A, 0x0B);
            writer.WriteCommand(0x0C, 0x0D);
            writer.WriteTimeSync(5678.25);
            writer.WriteEchoRequest(9.5f);
            writer.WriteEchoResponse(3.25f, 0.75f);
            writer.WriteFlow(4321, 77);
            writer.WriteFragment(sequence: 100, id: 0x80000000, count: 3, index: 2, queue: 9, data);
            writer.WriteFragment(sequence: 101, id: 0x12345678, count: 1, index: 0, queue: 4, ReadOnlySpan<byte>.Empty);

            const PacketHeaderFlags written =
                PacketHeaderFlags.BlobFragments | PacketHeaderFlags.ServerSwitch | PacketHeaderFlags.Referral | PacketHeaderFlags.RequestRetransmit |
                PacketHeaderFlags.RejectRetransmit | PacketHeaderFlags.AckSequence | PacketHeaderFlags.Disconnect | PacketHeaderFlags.WorldLoginRequest |
                PacketHeaderFlags.ConnectRequest | PacketHeaderFlags.ConnectResponse | PacketHeaderFlags.NetError | PacketHeaderFlags.CICMDCommand |
                PacketHeaderFlags.TimeSync | PacketHeaderFlags.EchoRequest | PacketHeaderFlags.EchoResponse | PacketHeaderFlags.Flow;

            Assert.AreEqual(written, writer.Flags);
            Assert.AreEqual(2 * WireFormat.FragmentHeaderSize + data.Length, writer.Fragments.Length);
            Assert.AreEqual(WireFormat.MaxDatagramSize - writer.Length, writer.Remaining);

            var length = writer.Finish(sequence: 0x01020304, id: 0x0506, time: 0x0708, iteration: 0x090A, key);

            Assert.AreEqual(writer.Length, length);
            Assert.AreEqual(WireFormat.HeaderSize + writer.PayloadLength, length);

            Assert.IsTrue(InboundPacket.TryParse(buffer.AsSpan(0, length), out var packet));

            Assert.AreEqual(0x01020304u, packet.Sequence);
            Assert.AreEqual(written | PacketHeaderFlags.EncryptedChecksum, packet.Flags);
            Assert.AreEqual((ushort)0x0506, packet.Id);
            Assert.AreEqual((ushort)0x0708, packet.Time);
            Assert.AreEqual((ushort)writer.PayloadLength, packet.Size);
            Assert.AreEqual((ushort)0x090A, packet.Iteration);

            Assert.AreEqual(writer.PayloadChecksum, packet.PayloadChecksum);
            Assert.AreEqual(key, packet.ChecksumKey);

            Assert.AreEqual(0x18u, packet.ServerSwitchSequence);
            Assert.AreEqual(7u, packet.ServerSwitchType);
            CollectionAssert.AreEqual(referral, packet.Referral.ToArray());
            CollectionAssert.AreEqual(new[] { 100u, 0xFFFFFFF0u }, PacketRebuilder.ToArray(packet.RetransmitRequest));
            CollectionAssert.AreEqual(new[] { 55u }, PacketRebuilder.ToArray(packet.RetransmitReject));
            Assert.AreEqual(1234u, packet.AckSequence);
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
            CollectionAssert.AreEqual(data, fragments.Current.Data.ToArray());

            Assert.IsTrue(fragments.MoveNext());
            Assert.AreEqual(101u, fragments.Current.Sequence);
            Assert.AreEqual(0x12345678u, fragments.Current.Id);
            Assert.AreEqual((ushort)1, fragments.Current.Count);
            Assert.AreEqual((ushort)0, fragments.Current.Index);
            Assert.AreEqual((ushort)4, fragments.Current.Queue);
            Assert.AreEqual(0, fragments.Current.Data.Length);

            Assert.IsFalse(fragments.MoveNext());
        }

        [TestMethod]
        public void NetErrorDisconnectAndLoginRequest_ReadBackAsWritten()
        {
            var buffer = new byte[WireFormat.MaxDatagramSize];

            var writer = new PacketWriter(buffer);
            writer.WriteNetErrorDisconnect(0x21, 0x22);
            var length = writer.Finish(sequence: 9, id: 1, time: 2, iteration: 3);

            Assert.IsTrue(InboundPacket.TryParse(buffer.AsSpan(0, length), out var packet));
            Assert.AreEqual(PacketHeaderFlags.NetErrorDisconnect, packet.Flags);
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.AreEqual(0x21u, packet.NetErrorDisconnectStringId);
            Assert.AreEqual(0x22u, packet.NetErrorDisconnectTableId);

            var login = Bytes(1, 99);

            writer = new PacketWriter(buffer);
            writer.WriteLoginRequest(login);
            length = writer.Finish(sequence: 0, id: 0, time: 0, iteration: 0);

            Assert.IsTrue(InboundPacket.TryParse(buffer.AsSpan(0, length), out packet));
            Assert.AreEqual(PacketHeaderFlags.LoginRequest, packet.Flags);
            Assert.IsTrue(packet.IsPlainChecksumValid);
            CollectionAssert.AreEqual(login, packet.LoginRequest.ToArray());
        }

        [TestMethod]
        public void RandomPackets_ReadBackAndAreWrittenAgainAsTheyWere()
        {
            var random = new Random(31337);
            var buffer = new byte[WireFormat.MaxDatagramSize];

            for (var i = 0; i < 50000; i++)
            {
                var length = RandomPackets.Write(random, buffer, out var key);
                var datagram = buffer.AsSpan(0, length);

                Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet), $"Round {i}");

                if (key.HasValue)
                {
                    Assert.IsTrue(packet.Has(PacketHeaderFlags.EncryptedChecksum), $"Round {i}");
                    Assert.AreEqual(key.Value, packet.ChecksumKey, $"Round {i}");
                }
                else
                {
                    Assert.IsFalse(packet.Has(PacketHeaderFlags.EncryptedChecksum), $"Round {i}");
                    Assert.IsTrue(packet.IsPlainChecksumValid, $"Round {i}");
                }

                Assert.IsTrue(datagram.SequenceEqual(PacketRebuilder.Rebuild(packet)), $"Round {i}");
            }
        }

        /// <summary>
        /// A server writes a packet when it is made, and gives it its sequence, its time and its key when it sends it.
        /// A retransmission changes only the header, and keeps the key.
        /// </summary>
        [TestMethod]
        public void WriteHeader_SealsAPacketAtItsSendAndAgainAtItsRetransmission()
        {
            const uint key = 0x1B2C3D4E;

            var buffer = new byte[WireFormat.MaxDatagramSize];
            var writer = new PacketWriter(buffer);

            writer.WriteAck(1234);
            writer.WriteFragment(sequence: 100, id: 0x80000000, count: 1, index: 0, queue: 9, Bytes(1, 30));

            var datagram = buffer.AsSpan(0, writer.Length).ToArray();
            var flags = writer.Flags | PacketHeaderFlags.EncryptedChecksum;
            var keyedPayloadChecksum = writer.PayloadChecksum ^ key;

            PacketWriter.WriteHeader(datagram, sequence: 77, flags, id: 11, time: 500, iteration: 1, keyedPayloadChecksum);

            Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet));
            Assert.AreEqual(77u, packet.Sequence);
            Assert.AreEqual(flags, packet.Flags);
            Assert.AreEqual((ushort)11, packet.Id);
            Assert.AreEqual((ushort)500, packet.Time);
            Assert.AreEqual((ushort)(datagram.Length - WireFormat.HeaderSize), packet.Size);
            Assert.AreEqual((ushort)1, packet.Iteration);
            Assert.AreEqual(key, packet.ChecksumKey);

            // The same as Finish writes
            var length = writer.Finish(sequence: 77, id: 11, time: 500, iteration: 1, key);
            CollectionAssert.AreEqual(buffer.AsSpan(0, length).ToArray(), datagram);

            var retransmission = (byte[])datagram.Clone();

            PacketWriter.WriteHeader(retransmission, sequence: 77, flags | PacketHeaderFlags.Retransmission, id: 11, time: 500, iteration: 2, keyedPayloadChecksum);

            Assert.IsTrue(InboundPacket.TryParse(retransmission, out packet));
            Assert.IsTrue(packet.Has(PacketHeaderFlags.Retransmission));
            Assert.AreEqual((ushort)2, packet.Iteration);
            Assert.AreEqual(key, packet.ChecksumKey);
            Assert.IsTrue(datagram.AsSpan(WireFormat.HeaderSize).SequenceEqual(retransmission.AsSpan(WireFormat.HeaderSize)));
        }

        [TestMethod]
        public void WriteFragments_CopiesTheFragmentsOfAnEarlierPacket()
        {
            var buffer = new byte[WireFormat.MaxDatagramSize];
            var writer = new PacketWriter(buffer);

            writer.WriteFragment(sequence: 100, id: 0x80000000, count: 2, index: 1, queue: 9, Bytes(1, 30));
            writer.WriteFragment(sequence: 101, id: 0x80000000, count: 1, index: 0, queue: 4, Bytes(50, 7));

            var fragments = writer.Fragments.ToArray();
            var fragmentsChecksum = writer.PayloadChecksum;

            var resendBuffer = new byte[WireFormat.MaxDatagramSize];
            var resend = new PacketWriter(resendBuffer);

            resend.WriteFlow(10, 20);
            var headersChecksum = resend.PayloadChecksum;
            resend.WriteFragments(fragments);

            Assert.AreEqual(headersChecksum + fragmentsChecksum, resend.PayloadChecksum);
            CollectionAssert.AreEqual(fragments, resend.Fragments.ToArray());

            var length = resend.Finish(sequence: 5, id: 1, time: 2, iteration: 3, retransmission: true);

            Assert.IsTrue(InboundPacket.TryParse(resendBuffer.AsSpan(0, length), out var packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.AreEqual(PacketHeaderFlags.Retransmission | PacketHeaderFlags.BlobFragments | PacketHeaderFlags.Flow, packet.Flags);
            CollectionAssert.AreEqual(fragments, packet.Fragments.ToArray());
        }

        [TestMethod]
        public void ADatagramTakesNoMoreThanItsLargestSize()
        {
            // A larger buffer gives no more room
            var buffer = new byte[2 * WireFormat.MaxDatagramSize];
            var writer = new PacketWriter(buffer);

            Assert.AreEqual(WireFormat.MaxPayloadSize, writer.Remaining);

            writer.WriteFragment(sequence: 1, id: 0, count: 1, index: 0, queue: 1, new byte[WireFormat.MaxFragmentDataSize]);

            Assert.AreEqual(WireFormat.MaxDatagramSize, writer.Length);
            Assert.AreEqual(0, writer.Remaining);

            var thrown = false;

            try
            {
                writer.WriteFragment(sequence: 2, id: 0, count: 1, index: 0, queue: 1, ReadOnlySpan<byte>.Empty);
            }
            catch (ArgumentOutOfRangeException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);

            // The largest list of sequence numbers fills a packet as well
            writer = new PacketWriter(buffer);
            writer.WriteRetransmitRequest(new uint[WireFormat.MaxSequenceListCount]);

            Assert.AreEqual(115, WireFormat.MaxSequenceListCount);
            Assert.AreEqual(0, writer.Remaining);

            // A smaller buffer gives less
            writer = new PacketWriter(buffer.AsSpan(0, WireFormat.HeaderSize + 4));
            writer.WriteAck(1);

            Assert.AreEqual(0, writer.Remaining);
        }

        private static byte[] Bytes(byte first, int length)
        {
            var bytes = new byte[length];

            for (var i = 0; i < length; i++)
                bytes[i] = (byte)(first + i);

            return bytes;
        }
    }
}
