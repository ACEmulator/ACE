using System;
using System.Buffers.Binary;
using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Common.Cryptography;
using ACE.Networking.Common.Packets;
using ACE.Server.Network;
using ACE.Server.Network.Packets;

using LibraryFlags = ACE.Networking.Common.Packets.PacketHeaderFlags;
using ServerFlags = ACE.Server.Network.PacketHeaderFlags;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// The packet reader and writer of ACE.Networking beside the server's own classes, before the server moves over to them.<para />
    /// A packet means the same bytes to both. The library's reader is the stricter one: it takes nothing that the server rejects.
    /// </summary>
    [TestClass]
    public class NetworkingLibraryPacketTests
    {
        /// <summary>
        /// The flags that ClientPacket reads from the buffer. The handshake goes through a BinaryReader, and the other headers are ones that a client doesn't send.
        /// </summary>
        private const LibraryFlags ReadByTheServer =
            LibraryFlags.Retransmission | LibraryFlags.EncryptedChecksum | LibraryFlags.BlobFragments | LibraryFlags.ServerSwitch |
            LibraryFlags.RequestRetransmit | LibraryFlags.RejectRetransmit | LibraryFlags.AckSequence | LibraryFlags.Disconnect |
            LibraryFlags.NetError | LibraryFlags.NetErrorDisconnect | LibraryFlags.CICMDCommand | LibraryFlags.TimeSync |
            LibraryFlags.EchoRequest | LibraryFlags.Flow;

        [TestMethod]
        public void TheServerReadsWhatTheLibraryWrites()
        {
            var random = new Random(6021);
            var buffer = new byte[1024];

            var seed = BitConverter.GetBytes(0x34A75CAFu);
            var clientKeys = new ISAAC(seed);
            var serverKeys = new CryptoSystem(seed);

            for (var i = 0; i < 20000; i++)
            {
                uint? key = random.Next(3) == 0 ? null : clientKeys.Next();

                var length = WriteClientPacket(random, buffer, key);

                var serverPacket = new ClientPacket();

                Assert.IsTrue(serverPacket.Unpack(buffer, length), $"Round {i}");
                Assert.IsTrue(serverPacket.VerifyCRC(serverKeys), $"Round {i}");

                Assert.IsTrue(InboundPacket.TryParse(buffer.AsSpan(0, length), out var packet), $"Round {i}");

                if (key.HasValue)
                    Assert.AreEqual(key.Value, packet.ChecksumKey, $"Round {i}");
                else
                    Assert.IsTrue(packet.IsPlainChecksumValid, $"Round {i}");

                AssertReadTheSame(serverPacket, packet);
            }
        }

        [TestMethod]
        public void TheLibraryTakesNoDamagedPacketThatTheServerRejects()
        {
            var random = new Random(911);
            var buffer = new byte[1024];

            var takenByBoth = 0;
            var takenByTheServerOnly = 0;

            const int rounds = 100000;

            for (var i = 0; i < rounds; i++)
            {
                var length = WriteClientPacket(random, buffer, random.Next(2) == 0 ? (uint)random.Next() : null);

                switch (random.Next(4))
                {
                    case 0:
                        // Cut short, with the size in the header to match
                        length = random.Next(WireFormat.HeaderSize, length + 1);
                        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(16), (ushort)(length - WireFormat.HeaderSize));
                        break;

                    case 1:
                        // Bytes behind the payload
                        length += random.Next(1, 20);
                        break;

                    default:
                        // Any one byte changed
                        buffer[random.Next(length)] ^= (byte)(1 << random.Next(8));
                        break;
                }

                var flags = (LibraryFlags)BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(4));

                if ((flags & ~ReadByTheServer) != 0)
                    continue;

                var serverPacket = new ClientPacket();
                var takenByTheServer = serverPacket.Unpack(buffer, length);

                if (!InboundPacket.TryParse(buffer.AsSpan(0, length), out var packet))
                {
                    if (takenByTheServer)
                        takenByTheServerOnly++;

                    continue;
                }

                Assert.IsTrue(takenByTheServer, $"Round {i}");

                AssertReadTheSame(serverPacket, packet);

                takenByBoth++;
            }

            // The comparison is worth something only when all three kinds are well represented
            Assert.IsGreaterThan(rounds / 10, takenByBoth);
            Assert.IsGreaterThan(rounds / 100, takenByTheServerOnly);
        }

        [TestMethod]
        public void TheLibraryWritesWhatTheServerWrites()
        {
            var random = new Random(8151);

            var expected = new byte[1024];
            var actual = new byte[WireFormat.MaxDatagramSize];

            for (var i = 0; i < 20000; i++)
            {
                var serverPacket = new ServerPacket();
                serverPacket.InitializeDataWriter();

                var writer = new PacketWriter(actual);
                var flags = ServerFlags.None;

                // The optional headers of NetworkSession.WriteOptionalHeaders

                if (random.Next(2) == 0)
                {
                    var sequence = (uint)random.Next();

                    flags |= ServerFlags.AckSequence;
                    serverPacket.DataWriter.Write(sequence);
                    writer.WriteAck(sequence);
                }

                if (random.Next(4) == 0)
                {
                    var time = random.NextDouble() * 1e9;

                    flags |= ServerFlags.TimeSync;
                    serverPacket.DataWriter.Write(time);
                    writer.WriteTimeSync(time);
                }

                if (random.Next(4) == 0)
                {
                    var clientTime = random.NextSingle() * 1000;
                    var holdingTime = random.NextSingle();

                    flags |= ServerFlags.EchoResponse;
                    serverPacket.DataWriter.Write(clientTime);
                    serverPacket.DataWriter.Write(holdingTime);
                    writer.WriteEchoResponse(clientTime, holdingTime);
                }

                for (var fragments = random.Next(5); fragments > 0 && writer.Remaining >= WireFormat.FragmentHeaderSize; fragments--)
                {
                    var room = Math.Min(writer.Remaining - WireFormat.FragmentHeaderSize, WireFormat.MaxFragmentDataSize);
                    var data = new byte[random.Next(8) == 0 ? room : random.Next(Math.Min(room, 60) + 1)];
                    random.NextBytes(data);

                    var fragment = new ServerPacketFragment(data);
                    fragment.Header.Sequence = (uint)random.Next();
                    fragment.Header.Id = 0x80000000;
                    fragment.Header.Count = (ushort)random.Next(1, 20);
                    fragment.Header.Index = (ushort)random.Next(fragment.Header.Count);
                    fragment.Header.Queue = (ushort)random.Next(1, 11);

                    flags |= ServerFlags.BlobFragments;
                    serverPacket.Fragments.Add(fragment);
                    writer.WriteFragment(fragment.Header.Sequence, fragment.Header.Id, fragment.Header.Count, fragment.Header.Index, fragment.Header.Queue, data);
                }

                uint? key = random.Next(3) == 0 ? null : (uint)random.Next();

                if (key.HasValue)
                {
                    flags |= ServerFlags.EncryptedChecksum;
                    serverPacket.IssacXor = key.Value;
                }

                serverPacket.Header.Flags = flags;
                serverPacket.Header.Sequence = (uint)random.Next();
                serverPacket.Header.Id = (ushort)random.Next(ushort.MaxValue + 1);
                serverPacket.Header.Time = (ushort)random.Next(ushort.MaxValue + 1);
                serverPacket.Header.Iteration = (ushort)random.Next(ushort.MaxValue + 1);

                serverPacket.CreateReadyToSendPacket(expected, out var size);

                var length = writer.Finish(serverPacket.Header.Sequence, serverPacket.Header.Id, serverPacket.Header.Time, serverPacket.Header.Iteration, key);

                Assert.AreEqual(Convert.ToHexStringLower(expected, 0, size), Convert.ToHexStringLower(actual, 0, length), $"Round {i}");

                Assert.IsTrue(InboundPacket.TryParse(expected.AsSpan(0, size), out var packet), $"Round {i}");

                if (key.HasValue)
                    Assert.AreEqual(key.Value, packet.ChecksumKey, $"Round {i}");
                else
                    Assert.IsTrue(packet.IsPlainChecksumValid, $"Round {i}");
            }
        }

        [TestMethod]
        public void TheServerReadsTheLibrarysLoginRequest()
        {
            var random = new Random(1802);
            var buffer = new byte[WireFormat.MaxDatagramSize];
            var body = new byte[WireFormat.MaxPayloadSize];

            for (var round = 0; round < 2000; round++)
            {
                // Passwords on both sides of 128 characters, where the packed length goes from one byte to two
                var account = RandomText(random, random.Next(1, 40));
                var password = RandomText(random, round % 4 == 0 ? random.Next(120, 140) : random.Next(1, 40));
                var timestamp = (uint)random.Next();

                var bodyLength = LoginRequestHeader.Write(body, "1802"u8, System.Text.Encoding.ASCII.GetBytes(account), System.Text.Encoding.ASCII.GetBytes(password), timestamp);

                var writer = new PacketWriter(buffer);
                writer.WriteLoginRequest(body.AsSpan(0, bodyLength));
                var length = writer.Finish(sequence: 0, id: 0, time: 0, iteration: 0);

                var serverPacket = new ClientPacket();

                Assert.IsTrue(serverPacket.Unpack(buffer, length), $"Round {round}");
                Assert.IsTrue(serverPacket.VerifyCRC(null), $"Round {round}");

                var serverRequest = new PacketInboundLoginRequest(serverPacket);

                Assert.AreEqual("1802", serverRequest.ClientVersion, $"Round {round}");
                Assert.AreEqual((uint)NetAuthType.AccountPassword, (uint)serverRequest.NetAuthType, $"Round {round}");
                Assert.AreEqual(timestamp, serverRequest.Timestamp, $"Round {round}");
                Assert.AreEqual(account, serverRequest.Account, $"Round {round}");
                Assert.AreEqual(password, serverRequest.Password, $"Round {round}");

                // And the library reads the same from the packet
                Assert.IsTrue(InboundPacket.TryParse(buffer.AsSpan(0, length), out var packet), $"Round {round}");
                Assert.IsTrue(LoginRequestHeader.TryParse(packet.LoginRequest, out var header), $"Round {round}");
                Assert.AreEqual(account, System.Text.Encoding.ASCII.GetString(header.Account), $"Round {round}");
                Assert.AreEqual(password, System.Text.Encoding.ASCII.GetString(header.Secret), $"Round {round}");
            }

            static string RandomText(Random random, int length)
            {
                var text = new char[length];

                for (var i = 0; i < length; i++)
                    text[i] = (char)random.Next('a', 'z' + 1);

                return new string(text);
            }
        }

        [TestMethod]
        public void TheLibraryReadsAndWritesTheServersHandshakePackets()
        {
            const double serverTime = 536068983.843;
            const ulong cookie = 0x4BDA540B588E3C6D;
            const uint clientId = 80;
            const uint serverSeed = 0x540D82BA;
            const uint clientSeed = 0x34A75CAF;
            const uint key = 0xCAFEF00D;

            var expected = new byte[1024];
            var actual = new byte[WireFormat.MaxDatagramSize];

            // The connect request
            ServerPacket serverPacket = new PacketOutboundConnectRequest(serverTime, cookie, clientId, BitConverter.GetBytes(serverSeed), BitConverter.GetBytes(clientSeed));
            var size = Seal(serverPacket, expected, null);

            Assert.IsTrue(InboundPacket.TryParse(expected.AsSpan(0, size), out var packet));
            Assert.AreEqual(LibraryFlags.ConnectRequest, packet.Flags);
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.AreEqual(serverTime, BinaryPrimitives.ReadDoubleLittleEndian(packet.ConnectRequest));
            Assert.AreEqual(cookie, BinaryPrimitives.ReadUInt64LittleEndian(packet.ConnectRequest.Slice(8)));
            Assert.AreEqual(clientId, BinaryPrimitives.ReadUInt32LittleEndian(packet.ConnectRequest.Slice(16)));
            Assert.AreEqual(serverSeed, BinaryPrimitives.ReadUInt32LittleEndian(packet.ConnectRequest.Slice(20)));
            Assert.AreEqual(clientSeed, BinaryPrimitives.ReadUInt32LittleEndian(packet.ConnectRequest.Slice(24)));

            var writer = new PacketWriter(actual);
            writer.WriteConnectRequest(packet.ConnectRequest);
            AssertTheSame(expected, size, actual, Finish(ref writer, serverPacket, null));

            // The referral to the world's port
            serverPacket = new PacketOutboundReferral(cookie, new[] { "203", "0", "113", "7" }, new byte[] { 198, 51, 100, 9 }, 9001, false, new byte[] { 10, 0, 0, 9 });
            size = Seal(serverPacket, expected, key);

            Assert.IsTrue(InboundPacket.TryParse(expected.AsSpan(0, size), out packet));
            Assert.AreEqual(LibraryFlags.EncryptedChecksum | LibraryFlags.Referral, packet.Flags);
            Assert.AreEqual(key, packet.ChecksumKey);
            Assert.AreEqual(cookie, BinaryPrimitives.ReadUInt64LittleEndian(packet.Referral));
            Assert.AreEqual((ushort)9001, BinaryPrimitives.ReadUInt16BigEndian(packet.Referral.Slice(10)));
            CollectionAssert.AreEqual(new byte[] { 198, 51, 100, 9 }, packet.Referral.Slice(12, 4).ToArray());

            writer = new PacketWriter(actual);
            writer.WriteReferral(packet.Referral);
            AssertTheSame(expected, size, actual, Finish(ref writer, serverPacket, key));

            // The server switch
            serverPacket = new PacketOutboundServerSwitch();
            size = Seal(serverPacket, expected, key);

            Assert.IsTrue(InboundPacket.TryParse(expected.AsSpan(0, size), out packet));
            Assert.AreEqual(LibraryFlags.EncryptedChecksum | LibraryFlags.ServerSwitch, packet.Flags);
            Assert.AreEqual(key, packet.ChecksumKey);
            Assert.AreEqual(0x18u, packet.ServerSwitchSequence);
            Assert.AreEqual(0u, packet.ServerSwitchType);

            writer = new PacketWriter(actual);
            writer.WriteServerSwitch(0x18, 0);
            AssertTheSame(expected, size, actual, Finish(ref writer, serverPacket, key));

            // The rejection of a request for retransmission
            serverPacket = new PacketRejectRetransmit(new List<uint> { 7, 9, 0xFFFFFFF0 });
            size = Seal(serverPacket, expected, null);

            Assert.IsTrue(InboundPacket.TryParse(expected.AsSpan(0, size), out packet));
            Assert.AreEqual(LibraryFlags.RejectRetransmit, packet.Flags);
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.AreEqual(3, packet.RetransmitReject.Count);
            Assert.AreEqual(7u, packet.RetransmitReject[0]);
            Assert.AreEqual(9u, packet.RetransmitReject[1]);
            Assert.AreEqual(0xFFFFFFF0u, packet.RetransmitReject[2]);

            writer = new PacketWriter(actual);
            writer.WriteRetransmitReject(new uint[] { 7, 9, 0xFFFFFFF0 });
            AssertTheSame(expected, size, actual, Finish(ref writer, serverPacket, null));
        }

        /// <summary>
        /// Gives the server's packet a header and writes its datagram. Returns the size of the datagram.
        /// </summary>
        private static int Seal(ServerPacket serverPacket, byte[] buffer, uint? key)
        {
            serverPacket.Header.Sequence = key.HasValue ? 5u : 0u;
            serverPacket.Header.Id = 11;
            serverPacket.Header.Time = 500;
            serverPacket.Header.Iteration = 2;

            if (key.HasValue)
                serverPacket.IssacXor = key.Value;

            serverPacket.CreateReadyToSendPacket(buffer, out var size);

            return size;
        }

        private static int Finish(ref PacketWriter writer, ServerPacket serverPacket, uint? key)
        {
            return writer.Finish(serverPacket.Header.Sequence, serverPacket.Header.Id, serverPacket.Header.Time, serverPacket.Header.Iteration, key);
        }

        private static void AssertTheSame(byte[] expected, int size, byte[] actual, int length)
        {
            Assert.AreEqual(Convert.ToHexStringLower(expected, 0, size), Convert.ToHexStringLower(actual, 0, length));
        }

        private static void AssertReadTheSame(ClientPacket serverPacket, in InboundPacket packet)
        {
            Assert.AreEqual(serverPacket.Header.Sequence, packet.Sequence);
            Assert.AreEqual((uint)serverPacket.Header.Flags, (uint)packet.Flags);
            Assert.AreEqual(serverPacket.Header.Checksum, packet.Checksum);
            Assert.AreEqual(serverPacket.Header.Id, packet.Id);
            Assert.AreEqual(serverPacket.Header.Time, packet.Time);
            Assert.AreEqual(serverPacket.Header.Size, packet.Size);
            Assert.AreEqual(serverPacket.Header.Iteration, packet.Iteration);

            Assert.AreEqual(serverPacket.Header.CalculateHash32(), packet.HeaderChecksum);

            var optional = serverPacket.HeaderOptional;

            if (packet.Has(LibraryFlags.RequestRetransmit))
                CollectionAssert.AreEqual(optional.RetransmitData, ToList(packet.RetransmitRequest));

            if (packet.Has(LibraryFlags.AckSequence))
                Assert.AreEqual(optional.AckSequence, packet.AckSequence);

            if (packet.Has(LibraryFlags.TimeSync))
                Assert.AreEqual(BitConverter.DoubleToUInt64Bits(optional.TimeSynch), BitConverter.DoubleToUInt64Bits(packet.TimeSync));

            if (packet.Has(LibraryFlags.EchoRequest))
                Assert.AreEqual(BitConverter.SingleToUInt32Bits(optional.EchoRequestClientTime), BitConverter.SingleToUInt32Bits(packet.EchoRequestTime));

            if (packet.Has(LibraryFlags.Flow))
            {
                Assert.AreEqual(optional.FlowBytes, packet.FlowBytes);
                Assert.AreEqual(optional.FlowInterval, packet.FlowInterval);
            }

            var payloadChecksum = optional.CalculateHash32();
            var index = 0;

            foreach (var fragment in packet.GetFragments())
            {
                Assert.IsLessThan(serverPacket.Fragments.Count, index);

                var serverFragment = (ClientPacketFragment)serverPacket.Fragments[index++];

                Assert.AreEqual(serverFragment.Header.Sequence, fragment.Sequence);
                Assert.AreEqual(serverFragment.Header.Id, fragment.Id);
                Assert.AreEqual(serverFragment.Header.Count, fragment.Count);
                Assert.AreEqual(serverFragment.Header.Size, (ushort)(WireFormat.FragmentHeaderSize + fragment.Data.Length));
                Assert.AreEqual(serverFragment.Header.Index, fragment.Index);
                Assert.AreEqual(serverFragment.Header.Queue, fragment.Queue);
                CollectionAssert.AreEqual(serverFragment.Data, fragment.Data.ToArray());

                payloadChecksum += serverFragment.CalculateHash32();
            }

            Assert.HasCount(index, serverPacket.Fragments);

            Assert.AreEqual(payloadChecksum, packet.PayloadChecksum);
        }

        /// <summary>
        /// Writes a valid packet with a random choice of the optional headers that a client sends and the server reads, and of fragments.
        /// Returns the length of the datagram.
        /// </summary>
        private static int WriteClientPacket(Random random, byte[] buffer, uint? key)
        {
            var writer = new PacketWriter(buffer);

            if (random.Next(4) == 0)
                writer.WriteServerSwitch((uint)random.Next(), (uint)random.Next());

            if (random.Next(4) == 0)
                writer.WriteRetransmitRequest(Sequences(random, random.Next(6)));

            if (random.Next(4) == 0)
                writer.WriteRetransmitReject(Sequences(random, random.Next(4)));

            if (random.Next(4) == 0)
                writer.WriteAck((uint)random.Next());

            if (random.Next(4) == 0)
                writer.WriteDisconnect();

            if (random.Next(4) == 0)
                writer.WriteNetError((uint)random.Next(), (uint)random.Next());

            if (random.Next(4) == 0)
                writer.WriteNetErrorDisconnect((uint)random.Next(), (uint)random.Next());

            if (random.Next(4) == 0)
                writer.WriteCommand((uint)random.Next(), (uint)random.Next());

            if (random.Next(4) == 0)
                writer.WriteTimeSync(random.NextDouble() * 1e9);

            if (random.Next(4) == 0)
                writer.WriteEchoRequest(random.NextSingle() * 1000);

            if (random.Next(4) == 0)
                writer.WriteFlow((uint)random.Next(), (ushort)random.Next(ushort.MaxValue + 1));

            for (var fragments = random.Next(5); fragments > 0 && writer.Remaining >= WireFormat.FragmentHeaderSize; fragments--)
            {
                var room = Math.Min(writer.Remaining - WireFormat.FragmentHeaderSize, WireFormat.MaxFragmentDataSize);
                var data = new byte[random.Next(8) == 0 ? room : random.Next(Math.Min(room, 60) + 1)];
                random.NextBytes(data);

                var count = (ushort)random.Next(1, 20);

                writer.WriteFragment((uint)random.Next(), (uint)random.Next(), count, (ushort)random.Next(count), (ushort)random.Next(1, 11), data);
            }

            return writer.Finish((uint)random.Next(), (ushort)random.Next(ushort.MaxValue + 1), (ushort)random.Next(ushort.MaxValue + 1),
                (ushort)random.Next(ushort.MaxValue + 1), key, retransmission: random.Next(8) == 0);
        }

        private static uint[] Sequences(Random random, int count)
        {
            var sequences = new uint[count];

            for (var i = 0; i < count; i++)
                sequences[i] = (uint)random.Next();

            return sequences;
        }

        private static List<uint> ToList(SequenceList list)
        {
            var sequences = new List<uint>(list.Count);

            for (var i = 0; i < list.Count; i++)
                sequences.Add(list[i]);

            return sequences;
        }
    }
}
