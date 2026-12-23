using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Client;
using ACE.Networking.Client.Protocol;
using ACE.Networking.Common;
using ACE.Networking.Common.Packets;
using ACE.Networking.Tests.Packets;

namespace ACE.Networking.Tests.Client
{
    /// <summary>
    /// Drives the client's protocol on a test clock against a server that the test plays.
    /// What is expected is the retail client's behaviour, as Mag-ACClient's protocol tests have it.
    /// </summary>
    [TestClass]
    public class ClientProtocolTests
    {
        private const PacketHeaderFlags Encrypted = PacketHeaderFlags.EncryptedChecksum;

        private const ushort WeenieQueue = 3;
        private const ushort LoginQueue = 4;
        private const ushort UIQueue = 9;

        [TestMethod]
        public void Login_SendsARequestWithAnEmptyHeader()
        {
            var harness = new ClientHarness();

            harness.Start();

            var sent = harness.Host.TakeSent().Single();

            Assert.AreEqual(ServerPort.Primary, sent.Port);
            Assert.AreEqual(PacketHeaderFlags.LoginRequest, sent.Flags);
            Assert.AreEqual(0u, sent.Sequence);
            Assert.AreEqual((ushort)0, sent.Id);
            Assert.AreEqual((ushort)0, sent.Interval);
            Assert.AreEqual((ushort)0, sent.Iteration);

            Assert.IsTrue(InboundPacket.TryParse(sent.Data, out var packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.IsTrue(LoginRequestHeader.TryParse(packet.LoginRequest, out var login));

            Assert.IsTrue(login.ClientVersion.SequenceEqual("1802"u8));
            Assert.AreEqual(NetAuthType.AccountPassword, login.AuthType);
            Assert.AreEqual(ClientHarness.UnixTime, login.Timestamp);
            Assert.IsTrue(login.Account.SequenceEqual("testaccount"u8));
            Assert.IsTrue(login.Secret.SequenceEqual("testpassword"u8));

            Assert.AreEqual(ClientConnectionState.LoggingIn, harness.Protocol.State);
        }

        [TestMethod]
        public void Login_GivesTheClientVersionItWasMadeWith()
        {
            var host = new FakeClientHost();
            var protocol = new ClientProtocol(host, ClientHarness.Account, ClientHarness.Password, "c119");

            protocol.Start(0, ClientHarness.UnixTime);

            var sent = host.TakeSent().Single();

            Assert.IsTrue(InboundPacket.TryParse(sent.Data, out var packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.IsTrue(LoginRequestHeader.TryParse(packet.LoginRequest, out var login));

            Assert.IsTrue(login.ClientVersion.SequenceEqual("c119"u8));
            Assert.IsTrue(login.Account.SequenceEqual("testaccount"u8));
            Assert.IsTrue(login.Secret.SequenceEqual("testpassword"u8));
        }

        [TestMethod]
        public void Login_ResendsEveryTwoSeconds_AndGivesUpAfterTwenty()
        {
            var harness = new ClientHarness();

            harness.Start();
            harness.AdvanceTo(39.9);

            var sent = harness.Host.TakeSent();

            Assert.HasCount(20, sent);

            for (var i = 0; i < sent.Length; i++)
            {
                Assert.AreEqual(PacketHeaderFlags.LoginRequest, sent[i].Flags);

                // Each one runs a millisecond late, and the next is timed from when it went
                Assert.AreEqual(i * 2.0, sent[i].Time, 0.03);
            }

            Assert.AreEqual(ClientConnectionState.LoggingIn, harness.Protocol.State);

            harness.AdvanceTo(40.1);

            Assert.IsEmpty(harness.Host.Sent);
            Assert.AreEqual(ClientConnectionState.Closed, harness.Protocol.State);
            Assert.AreEqual(DisconnectReason.LoginTimedOut, harness.Host.Closed.Reason);
        }

        [TestMethod]
        public void ConnectRequest_IsAnsweredOnTheSecondPort_UntilTheServerSpeaks()
        {
            var harness = new ClientHarness();

            harness.Start();
            harness.Host.TakeSent();

            harness.Now = 0.1;

            Assert.AreEqual(DropReason.None, harness.Deliver(harness.Server.ConnectRequest()));
            Assert.AreEqual(ClientConnectionState.Connecting, harness.Protocol.State);

            // A repeat of the same request changes nothing
            Assert.AreEqual(DropReason.Duplicate, harness.Deliver(harness.Server.ConnectRequest()));

            harness.AdvanceTo(1.0);

            var sent = harness.Host.TakeSent();

            // Sent at once, then every third of a second
            Assert.HasCount(3, sent);
            Assert.AreEqual(0.1, sent[0].Time, 0.001);
            Assert.AreEqual(0.434, sent[1].Time, 0.002);
            Assert.AreEqual(0.768, sent[2].Time, 0.003);

            foreach (var datagram in sent)
            {
                Assert.AreEqual(ServerPort.Secondary, datagram.Port);
                Assert.AreEqual(PacketHeaderFlags.ConnectResponse, datagram.Flags);
                Assert.AreEqual(0u, datagram.Sequence);
                Assert.AreEqual(TestServer.ClientNetId, datagram.Id);
                Assert.AreEqual(harness.Server.Iteration, datagram.Iteration);
                Assert.AreEqual((ushort)0, datagram.Interval);

                Assert.IsTrue(InboundPacket.TryParse(datagram.Data, out var packet));
                Assert.IsTrue(packet.IsPlainChecksumValid);
                Assert.AreEqual(TestServer.Cookie, packet.ConnectResponse);
            }

            harness.Deliver(harness.Server.Send((ref PacketWriter writer) => writer.WriteTimeSync(TestServer.StartTime)));

            Assert.AreEqual(ClientConnectionState.Connected, harness.Protocol.State);

            harness.Host.TakeSent();
            harness.AdvanceTo(1.9);

            Assert.IsFalse(harness.Host.Sent.Any(datagram => datagram.Has(PacketHeaderFlags.ConnectResponse)));

            CollectionAssert.AreEqual(new[] { ClientConnectionState.LoggingIn, ClientConnectionState.Connecting, ClientConnectionState.Connected }, harness.Host.States);
        }

        [TestMethod]
        public void TheServersClock_IsKnownFromTheFirstTimeSync_AndFollowsTheLastOne()
        {
            var harness = new ClientHarness();

            harness.Start();
            harness.Deliver(harness.Server.ConnectRequest());

            // The connect request has the server's time too. Retail sets its clock by a TimeSync alone.
            Assert.IsNull(harness.Protocol.GetServerTime(harness.Now));

            harness.Now = 0.25;
            harness.Deliver(harness.Server.Send((ref PacketWriter writer) => writer.WriteTimeSync(TestServer.StartTime + 0.25)));

            Assert.AreEqual(TestServer.StartTime + 0.25, harness.Protocol.GetServerTime(0.25).Value, 0.000001);
            Assert.AreEqual(TestServer.StartTime + 3, harness.Protocol.GetServerTime(3).Value, 0.000001);

            // The server's clock is two seconds ahead of where the client had it
            harness.Now = 5;
            harness.Deliver(harness.Server.Send((ref PacketWriter writer) => writer.WriteTimeSync(TestServer.StartTime + 7)));

            Assert.AreEqual(TestServer.StartTime + 8, harness.Protocol.GetServerTime(6).Value, 0.000001);
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        [DataRow(double.NegativeInfinity)]
        public void ATimeThatIsNotANumber_IsIgnored(double time)
        {
            var harness = new ClientHarness();

            harness.Connect();
            harness.Now = 1;

            // No key is needed for this one
            harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteTimeSync(time)));

            Assert.AreEqual(TestServer.StartTime + 1, harness.Protocol.GetServerTime(1).Value, 0.000001);
            Assert.IsTrue(double.IsFinite(harness.Protocol.GetNextUpdateTime()));
        }

        [TestMethod]
        public void FirstTimeSync_BringsAnAckAtOnce_ThenOneEveryTwoSeconds()
        {
            var harness = new ClientHarness();

            harness.Start();
            harness.Deliver(harness.Server.ConnectRequest());
            harness.Host.TakeSent();

            harness.Now = 0.25;
            harness.Deliver(harness.Server.Send((ref PacketWriter writer) => writer.WriteTimeSync(TestServer.StartTime + 0.25)));

            // Nothing with a sequence of its own has gone out yet, so the acknowledgement repeats sequence 1, in the clear
            var first = harness.Host.TakeSent().Single();

            Assert.AreEqual(PacketHeaderFlags.AckSequence, first.Flags);
            Assert.AreEqual(1u, first.Sequence);
            Assert.AreEqual(TestServer.ClientNetId, first.Id);
            Assert.AreEqual((ushort)1, first.Interval);

            Assert.IsTrue(InboundPacket.TryParse(first.Data, out var packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.AreEqual(2u, packet.AckSequence);

            harness.AdvanceTo(6.5);

            var acks = harness.Host.TakeSent().Where(datagram => datagram.Has(PacketHeaderFlags.AckSequence)).ToArray();

            Assert.HasCount(3, acks);
            Assert.AreEqual(2.25, acks[0].Time, 0.01);
            Assert.AreEqual(4.25, acks[1].Time, 0.01);
            Assert.AreEqual(6.25, acks[2].Time, 0.01);
        }

        [TestMethod]
        public void Send_GoesOutWithASequenceAndAKey()
        {
            var harness = new ClientHarness();
            var keys = new KeyStream(TestServer.ClientSeed);

            harness.Connect();

            harness.Send(new byte[] { 0xB1, 0xF7, 0x00, 0x00, 0x01, 0x02 }, WeenieQueue);
            harness.Send(new byte[] { 0xC8, 0xF7, 0x00, 0x00 }, LoginQueue);

            var sent = harness.Host.TakeSent();

            Assert.HasCount(2, sent);

            // The first packet of a connection with a sequence of its own is number 2
            Assert.AreEqual(PacketHeaderFlags.BlobFragments | Encrypted, sent[0].Flags);
            Assert.AreEqual(2u, sent[0].Sequence);
            Assert.AreEqual(ServerPort.Primary, sent[0].Port);
            Assert.AreEqual(3u, sent[1].Sequence);

            Assert.IsTrue(InboundPacket.TryParse(sent[0].Data, out var packet));
            Assert.AreEqual(keys[2], packet.ChecksumKey);

            var first = SingleFragment(sent[0]);

            Assert.AreEqual(1u, first.Sequence);
            Assert.AreEqual(0x03000001u, first.Id);
            Assert.AreEqual((ushort)1, first.Count);
            Assert.AreEqual((ushort)0, first.Index);
            Assert.AreEqual(WeenieQueue, first.Queue);
            CollectionAssert.AreEqual(new byte[] { 0xB1, 0xF7, 0x00, 0x00, 0x01, 0x02 }, first.Data);

            // Queues 4, 5 and 8 are marked for the logon connection, and the stamp follows the message's number
            var second = SingleFragment(sent[1]);

            Assert.AreEqual(2u, second.Sequence);
            Assert.AreEqual(0x23000002u, second.Id);
            Assert.AreEqual(LoginQueue, second.Queue);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => harness.Protocol.Send((GameMessageGroup)0, new byte[4]));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => harness.Protocol.Send((GameMessageGroup)12, new byte[4]));
            Assert.ThrowsExactly<ArgumentException>(() => harness.Protocol.Send(GameMessageGroup.WeenieQueue, ReadOnlySpan<byte>.Empty));
        }

        [TestMethod]
        public void Send_MessagesQueuedTogether_ShareAPacketInRetailsOrder()
        {
            var harness = new ClientHarness();

            harness.Connect();

            // Four messages before one update, as a retail client queues several within one frame
            for (byte i = 1; i <= 4; i++)
                harness.Protocol.Send(GameMessageGroup.WeenieQueue, new byte[] { i, 0, 0, 0 });

            harness.Protocol.Update(harness.Now);

            var fragments = Fragments(harness.Host.TakeSent().Single());

            // retail: the first queued leaves first, and then the rest, newest first
            CollectionAssert.AreEqual(new uint[] { 1, 4, 3, 2 }, fragments.Select(fragment => fragment.Sequence).ToArray());
            CollectionAssert.AreEqual(new byte[] { 4, 0, 0, 0 }, fragments[1].Data);
        }

        [TestMethod]
        public void Send_SplitsALongMessageIntoFragments()
        {
            var harness = new ClientHarness();

            harness.Connect();

            var message = new byte[1000];
            new Random(1).NextBytes(message);

            harness.Send(message, WeenieQueue);

            var sent = harness.Host.TakeSent();

            Assert.HasCount(3, sent);

            var received = new List<byte>();

            for (var i = 0; i < sent.Length; i++)
            {
                Assert.AreEqual((uint)(2 + i), sent[i].Sequence);

                var fragment = SingleFragment(sent[i]);

                Assert.AreEqual(1u, fragment.Sequence);
                Assert.AreEqual((ushort)3, fragment.Count);
                Assert.AreEqual((ushort)i, fragment.Index);
                Assert.HasCount(i < 2 ? 448 : 104, fragment.Data);

                received.AddRange(fragment.Data);
            }

            CollectionAssert.AreEqual(message, received);
        }

        [TestMethod]
        public void Send_KeepsEachMessageWhole_WhenTheirBufferGrowsAndIsUsedAgain()
        {
            var harness = new ClientHarness();

            harness.Connect();

            var random = new Random(2);
            var sequence = 1u;

            // Queued together, with a long one that makes the buffer grow under the first; then again, once those have gone out
            foreach (var lengths in new[] { new[] { 700, 40000, 24 }, new[] { 60, 2000 }, new[] { 12 } })
            {
                var messages = new Dictionary<uint, byte[]>();

                foreach (var length in lengths)
                {
                    var message = new byte[length];

                    random.NextBytes(message);

                    messages.Add(sequence++, message);
                    harness.Protocol.Send(GameMessageGroup.WeenieQueue, message);
                }

                harness.Protocol.Update(harness.Now);

                // A short last fragment can leave in an earlier packet than the fragments before it
                var received = messages.Keys.ToDictionary(key => key, key => new SortedDictionary<ushort, byte[]>());

                foreach (var datagram in harness.Host.TakeSent())
                {
                    foreach (var fragment in Fragments(datagram))
                        received[fragment.Sequence].Add(fragment.Index, fragment.Data);
                }

                foreach (var (key, message) in messages)
                    CollectionAssert.AreEqual(message, received[key].Values.SelectMany(data => data).ToArray());
            }
        }

        [TestMethod]
        public void Send_FromInsideASend_WaitsWholeForTheNextUpdate()
        {
            var harness = new ClientHarness();

            harness.Connect();

            var first = new byte[] { 1, 1, 1, 1, 1, 1, 1, 1 };
            var inside = new byte[] { 2, 2, 2, 2, 2, 2, 2, 2 };
            var later = Enumerable.Repeat((byte)3, 24).ToArray();

            harness.Host.Sending = () =>
            {
                harness.Host.Sending = null;
                harness.Protocol.Send(GameMessageGroup.WeenieQueue, inside);
            };

            harness.Send(first, WeenieQueue);

            CollectionAssert.AreEqual(first, SingleFragment(harness.Host.TakeSent().Single()).Data);

            // The one queued from inside the send is still waiting when the next is queued
            harness.Send(later, WeenieQueue);

            var fragments = Fragments(harness.Host.TakeSent().Single());

            Assert.HasCount(2, fragments);
            CollectionAssert.AreEqual(inside, fragments.Single(fragment => fragment.Sequence == 2).Data);
            CollectionAssert.AreEqual(later, fragments.Single(fragment => fragment.Sequence == 3).Data);
        }

        [TestMethod]
        public void TheServersFirstPacket_Connects_BeforeItsMessagesAreHandedOut()
        {
            var harness = new ClientHarness();
            var states = new List<ClientConnectionState>();

            harness.Host.Receiving = () => states.Add(harness.Protocol.State);

            harness.Start();
            harness.Deliver(harness.Server.ConnectRequest());

            Assert.AreEqual(ClientConnectionState.Connecting, harness.Protocol.State);

            harness.Deliver(harness.Server.SendMessage(1, LoginQueue, new byte[] { 1, 0, 0, 0 }));

            CollectionAssert.AreEqual(new[] { ClientConnectionState.Connected }, states);
            CollectionAssert.AreEqual(new[] { ClientConnectionState.LoggingIn, ClientConnectionState.Connecting, ClientConnectionState.Connected }, harness.Host.States);
        }

        [TestMethod]
        public void AMessage_CanBeAnswered_FromInsideTheCallThatHandsItOut()
        {
            var harness = new ClientHarness();

            harness.Start();
            harness.Deliver(harness.Server.ConnectRequest());

            // Each message goes straight back
            harness.Host.Receiving = () =>
            {
                harness.Protocol.Send(GameMessageGroup.WeenieQueue, harness.Host.Messages[^1].Data);
                harness.Protocol.Update(harness.Now);
            };

            var first = new byte[] { 1, 1, 1, 1 };
            var second = new byte[] { 2, 2, 2, 2, 2, 2, 2, 2 };
            var third = Enumerable.Repeat((byte)3, 12).ToArray();
            var fourth = new byte[1000];

            new Random(4).NextBytes(fourth);

            // The server's first packet, which is what connects
            harness.Deliver(harness.Server.SendMessage(1, UIQueue, first));

            // Two messages in one packet
            harness.Deliver(harness.Server.Send((ref PacketWriter writer) =>
            {
                writer.WriteFragment(2, 0x80000000, count: 1, index: 0, UIQueue, second);
                writer.WriteFragment(3, 0x80000000, count: 1, index: 0, UIQueue, third);
            }));

            // One message in three packets
            harness.Deliver(harness.Server.SendFragment(4, 3, 0, UIQueue, fourth.AsSpan(0, 448).ToArray()));
            harness.Deliver(harness.Server.SendFragment(4, 3, 1, UIQueue, fourth.AsSpan(448, 448).ToArray()));
            harness.Deliver(harness.Server.SendFragment(4, 3, 2, UIQueue, fourth.AsSpan(896).ToArray()));

            var expected = new[] { first, second, third, fourth };

            Assert.HasCount(expected.Length, harness.Host.Messages);

            // The answers, each put together from its fragments, by the number that the client gave it
            var answers = new SortedDictionary<uint, SortedDictionary<ushort, byte[]>>();

            foreach (var datagram in harness.Host.TakeSent())
            {
                if (!InboundPacket.TryParse(datagram.Data, out var packet) || !packet.Has(PacketHeaderFlags.BlobFragments))
                    continue;

                foreach (var fragment in Fragments(datagram))
                {
                    if (!answers.TryGetValue(fragment.Sequence, out var parts))
                        answers[fragment.Sequence] = parts = new SortedDictionary<ushort, byte[]>();

                    parts.Add(fragment.Index, fragment.Data);
                }
            }

            Assert.HasCount(expected.Length, answers);

            for (var i = 0; i < expected.Length; i++)
            {
                CollectionAssert.AreEqual(expected[i], harness.Host.Messages[i].Data);
                CollectionAssert.AreEqual(expected[i], answers[(uint)i + 1].Values.SelectMany(part => part).ToArray());
            }
        }

        [TestMethod]
        public void Receive_ReassemblesFragmentsInAnyOrder()
        {
            var harness = new ClientHarness();

            harness.Connect();

            var message = new byte[1000];
            new Random(2).NextBytes(message);

            var first = harness.Server.SendFragment(50, 3, 0, UIQueue, message.AsSpan(0, 448).ToArray());
            var second = harness.Server.SendFragment(50, 3, 1, UIQueue, message.AsSpan(448, 448).ToArray());
            var third = harness.Server.SendFragment(50, 3, 2, UIQueue, message.AsSpan(896).ToArray());

            harness.Deliver(third);
            harness.Deliver(first);

            Assert.IsEmpty(harness.Host.Messages);
            Assert.AreEqual(1, harness.Protocol.PartialMessages);

            harness.Deliver(second);

            Assert.HasCount(1, harness.Host.Messages);
            Assert.AreEqual(0, harness.Protocol.PartialMessages);
            Assert.AreEqual(UIQueue, harness.Host.Messages[0].Queue);
            CollectionAssert.AreEqual(message, harness.Host.Messages[0].Data);
        }

        [TestMethod]
        public void Receive_MessagesUnderAPlainChecksum_AreNotTaken()
        {
            var harness = new ClientHarness();

            harness.Connect();

            // Anybody can work out a plain checksum
            harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteFragment(60, 0x80000000, 1, 0, UIQueue, new byte[] { 1, 0, 0, 0 })));

            Assert.IsEmpty(harness.Host.Messages);

            // And a message for a queue that the client doesn't have is dropped, as retail drops it
            harness.Deliver(harness.Server.SendMessage(61, 12, new byte[] { 2, 0, 0, 0 }));
            harness.Deliver(harness.Server.SendMessage(62, 0, new byte[] { 3, 0, 0, 0 }));

            Assert.IsEmpty(harness.Host.Messages);

            harness.Deliver(harness.Server.SendMessage(63, UIQueue, new byte[] { 4, 0, 0, 0 }));

            Assert.HasCount(1, harness.Host.Messages);
        }

        [TestMethod]
        public void Receive_AGapBringsARetransmitRequest_AndTheResendIsAccepted()
        {
            var harness = new ClientHarness();

            harness.Connect();

            var lost = harness.Server.SendMessage(60, UIQueue, new byte[] { 1, 0, 0, 0 });

            Assert.IsNotNull(lost);

            harness.Now = 0.3;
            harness.Deliver(harness.Server.SendMessage(61, UIQueue, new byte[] { 2, 0, 0, 0 }));

            Assert.HasCount(1, harness.Host.Messages);

            // Requests share the acknowledgement's timer: none until 0.6 s after the acknowledgement that went out on connecting
            Assert.IsEmpty(harness.Host.Sent);

            harness.AdvanceTo(0.84);

            Assert.IsEmpty(harness.Host.Sent);

            harness.AdvanceTo(0.9);

            var request = harness.Host.TakeSent().Single();

            // A request on its own has a plain checksum
            Assert.AreEqual(PacketHeaderFlags.RequestRetransmit, request.Flags);
            Assert.AreEqual(1u, request.Sequence);

            Assert.IsTrue(InboundPacket.TryParse(request.Data, out var packet));
            Assert.IsTrue(packet.IsPlainChecksumValid);
            Assert.AreEqual(1, packet.RetransmitRequest.Count);
            Assert.AreEqual(3u, packet.RetransmitRequest[0]);

            // Still missing, so it asks again, and doesn't acknowledge
            harness.AdvanceTo(1.5);

            Assert.AreEqual(PacketHeaderFlags.RequestRetransmit, harness.Host.TakeSent().Single().Flags);

            Assert.AreEqual(DropReason.None, harness.Deliver(harness.Server.Resend(3)));
            Assert.HasCount(2, harness.Host.Messages);

            // A second copy is dropped
            var dropped = harness.Protocol.DatagramsDropped;

            Assert.AreEqual(DropReason.Duplicate, harness.Deliver(harness.Server.Resend(3)));
            Assert.AreEqual(dropped + 1, harness.Protocol.DatagramsDropped);
            Assert.HasCount(2, harness.Host.Messages);

            harness.AdvanceTo(4.0);

            var ack = harness.Host.TakeSent().First();

            Assert.IsTrue(ack.Has(PacketHeaderFlags.AckSequence));
            Assert.IsFalse(ack.Has(PacketHeaderFlags.RequestRetransmit));

            Assert.IsTrue(InboundPacket.TryParse(ack.Data, out packet));
            Assert.AreEqual(4u, packet.AckSequence);
        }

        [TestMethod]
        public void ServerReject_StopsTheRequestsForThatSequence()
        {
            var harness = new ClientHarness();

            harness.Connect();

            // Sequence 3 is lost
            harness.Server.SendMessage(60, UIQueue, new byte[] { 1, 0, 0, 0 });

            harness.Now = 0.3;
            harness.Deliver(harness.Server.SendMessage(61, UIQueue, new byte[] { 2, 0, 0, 0 }));

            harness.AdvanceTo(0.9);

            Assert.AreEqual(PacketHeaderFlags.RequestRetransmit, harness.Host.TakeSent().Single().Flags);

            // The server no longer has it
            harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteRetransmitReject(new uint[] { 3 })));

            harness.AdvanceTo(4.0);

            var sent = harness.Host.TakeSent();

            Assert.IsFalse(sent.Any(datagram => datagram.Has(PacketHeaderFlags.RequestRetransmit)));

            Assert.IsTrue(InboundPacket.TryParse(sent.First(datagram => datagram.Has(PacketHeaderFlags.AckSequence)).Data, out var packet));
            Assert.AreEqual(4u, packet.AckSequence);
        }

        [TestMethod]
        public void ServerRetransmitRequest_ResendsWithTheSameKey_OrRejects()
        {
            var harness = new ClientHarness();

            harness.Connect();

            // The server never sees the original
            harness.Send(new byte[] { 0xB1, 0xF7, 0x00, 0x00 }, WeenieQueue);

            var original = harness.Host.TakeSent().Single();

            harness.Now = 0.5;
            harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteRetransmitRequest(new uint[] { 2, 99 })));

            var sent = harness.Host.TakeSent();

            Assert.HasCount(2, sent);

            // The resend: the same sequence, the same key, marked as a retransmission
            Assert.AreEqual(PacketHeaderFlags.Retransmission | Encrypted | PacketHeaderFlags.BlobFragments, sent[0].Flags);
            Assert.AreEqual(2u, sent[0].Sequence);
            Assert.AreEqual(1, harness.Protocol.PacketsResent);

            Assert.IsTrue(InboundPacket.TryParse(original.Data, out var first));
            Assert.IsTrue(InboundPacket.TryParse(sent[0].Data, out var again));
            Assert.AreEqual(first.ChecksumKey, again.ChecksumKey);

            CollectionAssert.AreEqual(new byte[] { 0xB1, 0xF7, 0x00, 0x00 }, SingleFragment(sent[0]).Data);

            // Sequence 99 was never sent, so it is refused, in the clear
            Assert.AreEqual(PacketHeaderFlags.RejectRetransmit, sent[1].Flags);

            Assert.IsTrue(InboundPacket.TryParse(sent[1].Data, out var reject));
            Assert.IsTrue(reject.IsPlainChecksumValid);
            Assert.AreEqual(1, reject.RetransmitReject.Count);
            Assert.AreEqual(99u, reject.RetransmitReject[0]);
        }

        [TestMethod]
        public void ServerAck_ReleasesOlderSentPackets()
        {
            var harness = new ClientHarness();

            harness.Connect();

            harness.Send(new byte[] { 1, 0, 0, 0 }, WeenieQueue);
            harness.Send(new byte[] { 2, 0, 0, 0 }, WeenieQueue);

            Assert.AreEqual(2, harness.Protocol.UnacknowledgedPackets);

            // Like retail, the packet with the acknowledged sequence itself is kept
            harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteAck(3)));

            Assert.AreEqual(1, harness.Protocol.UnacknowledgedPackets);
        }

        [TestMethod]
        public void Flow_ReportsTheBytesOfEachServerInterval_AndWaitsForAnAck()
        {
            var harness = new ClientHarness();

            harness.Connect();

            harness.Now = 0.5;
            harness.Server.Interval = 100;

            var counted = harness.Server.SendMessage(70, UIQueue, new byte[40]);

            harness.Deliver(counted);

            harness.Now = 1.0;
            harness.Server.Interval = 101;
            harness.Deliver(harness.Server.SendMessage(71, UIQueue, new byte[8]));

            // A flow report doesn't go out on its own
            harness.AdvanceTo(2.2);

            Assert.IsEmpty(harness.Host.Sent);

            harness.AdvanceTo(2.3);

            var sent = harness.Host.TakeSent().Single();

            Assert.AreEqual(PacketHeaderFlags.AckSequence | PacketHeaderFlags.Flow | Encrypted, sent.Flags);
            Assert.AreEqual(2u, sent.Sequence);

            Assert.IsTrue(InboundPacket.TryParse(sent.Data, out var packet));
            Assert.AreEqual((uint)counted.Length, packet.FlowBytes);
            Assert.AreEqual((ushort)100, packet.FlowInterval);
            Assert.AreEqual(4u, packet.AckSequence);
        }

        [TestMethod]
        public void TimeSyncAndEcho_GoEverySixIntervals()
        {
            var harness = new ClientHarness();

            harness.Connect();

            // A server that sends something every second, each in a new interval, as ACE does
            var sent = new List<SentDatagram>();

            for (var second = 1; second <= 31; second++)
            {
                harness.AdvanceTo(second);
                harness.Server.Interval = (ushort)(100 + second);
                harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteAck(1)));

                sent.AddRange(harness.Host.TakeSent());
            }

            var syncs = sent.Where(datagram => datagram.Has(PacketHeaderFlags.TimeSync)).ToArray();
            var times = string.Join(", ", syncs.Select(datagram => datagram.Time.ToString("F2")));

            // Queued every 3 seconds, then sent with the next packet that goes out, so the gaps vary around that
            Assert.HasCount(10, syncs, times);

            for (var i = 1; i < syncs.Length; i++)
            {
                var gap = syncs[i].Time - syncs[i - 1].Time;

                Assert.IsTrue(gap > 1.9 && gap < 4.1, times);
            }

            foreach (var datagram in syncs)
            {
                Assert.IsTrue(datagram.Has(PacketHeaderFlags.EchoRequest));
                Assert.IsTrue(datagram.Has(Encrypted));

                // The time sync carries the server's clock, the echo the client's own
                Assert.IsTrue(InboundPacket.TryParse(datagram.Data, out var packet));
                Assert.AreEqual(TestServer.StartTime + datagram.Time, packet.TimeSync, 0.001);
                Assert.AreEqual(datagram.Time, packet.EchoRequestTime, 0.001);
            }
        }

        [TestMethod]
        public void KeepAlive_GoesToTheSecondPortEvery220Intervals()
        {
            var harness = new ClientHarness();

            harness.Connect();

            // The interval counter passes 220 half-seconds 109.5 s after the connect request, because the first step counts at once.
            // A retail capture shows the same: 109.86 s.
            harness.AdvanceTo(109.4);

            Assert.IsFalse(harness.Host.TakeSent().Any(datagram => datagram.Has(PacketHeaderFlags.CICMDCommand)));

            harness.AdvanceTo(113);

            var keepAlive = harness.Host.TakeSent().Single(datagram => datagram.Has(PacketHeaderFlags.CICMDCommand));

            Assert.AreEqual(ServerPort.Secondary, keepAlive.Port);
            Assert.AreEqual(PacketHeaderFlags.CICMDCommand, keepAlive.Flags);
            Assert.AreEqual(0u, keepAlive.Sequence);
            Assert.AreEqual((ushort)0, keepAlive.Id);
            Assert.AreEqual((ushort)0, keepAlive.Iteration);
            CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0, 0, 0, 0, 0 }, keepAlive.Data.AsSpan(WireFormat.HeaderSize).ToArray());
        }

        [TestMethod]
        public void LogOff_SendsTheEmptyDisconnectHeader()
        {
            var harness = new ClientHarness();

            harness.Connect();
            harness.Protocol.LogOff();

            var sent = harness.Host.TakeSent().Single();

            Assert.AreEqual(ServerPort.Primary, sent.Port);
            Assert.AreEqual(PacketHeaderFlags.Disconnect, sent.Flags);
            Assert.AreEqual(0u, sent.Sequence);
            Assert.AreEqual(TestServer.ClientNetId, sent.Id);
            Assert.AreEqual(harness.Server.Iteration, sent.Iteration);
            Assert.HasCount(WireFormat.HeaderSize, sent.Data);

            Assert.AreEqual(ClientConnectionState.Closed, harness.Protocol.State);
            Assert.AreEqual(DisconnectReason.LoggedOff, harness.Host.Closed.Reason);
            Assert.IsTrue(double.IsPositiveInfinity(harness.Protocol.GetNextUpdateTime()));

            Assert.ThrowsExactly<InvalidOperationException>(() => harness.Protocol.Send(GameMessageGroup.WeenieQueue, new byte[4]));
        }

        [TestMethod]
        public void Silence_ClosesTheConnectionAfter140Seconds()
        {
            var harness = new ClientHarness();

            harness.Connect();
            harness.AdvanceTo(140.2);

            Assert.AreEqual(ClientConnectionState.Connected, harness.Protocol.State);

            harness.Host.TakeSent();
            harness.AdvanceTo(140.3);

            Assert.AreEqual(ClientConnectionState.Closed, harness.Protocol.State);
            Assert.AreEqual(DisconnectReason.TimedOut, harness.Host.Closed.Reason);

            // The last thing sent is an empty NetError, with a sequence of its own
            var last = harness.Host.TakeSent().Last();

            Assert.AreEqual(PacketHeaderFlags.NetErrorDisconnect | Encrypted, last.Flags);

            Assert.IsTrue(InboundPacket.TryParse(last.Data, out var packet));
            Assert.AreEqual(0u, packet.NetErrorDisconnectStringId);
            Assert.AreEqual(0u, packet.NetErrorDisconnectTableId);
        }

        [TestMethod]
        public void ServerDisconnect_IsAnswered_AndCloses()
        {
            var harness = new ClientHarness();

            harness.Connect();

            harness.Now = 1.0;
            harness.Deliver(harness.Server.Send((ref PacketWriter writer) => writer.WriteNetErrorDisconnect(0x0CB97674, 8)));

            var reply = harness.Host.TakeSent().Single();

            Assert.AreEqual(PacketHeaderFlags.NetErrorDisconnect | Encrypted, reply.Flags);
            Assert.AreEqual(2u, reply.Sequence);
            Assert.AreEqual(ServerPort.Primary, reply.Port);

            // Its checksum uses the client's first key
            Assert.IsTrue(InboundPacket.TryParse(reply.Data, out var packet));
            Assert.AreEqual(new KeyStream(TestServer.ClientSeed)[2], packet.ChecksumKey);

            Assert.AreEqual(ClientConnectionState.Closed, harness.Protocol.State);
            Assert.AreEqual(new ConnectionClosed(DisconnectReason.ServerDisconnected, 0x0CB97674, 8), harness.Host.Closed);
        }

        [TestMethod]
        public void ServerError_Closes()
        {
            var harness = new ClientHarness();

            harness.Connect();
            harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteNetError(123, 4)));

            Assert.AreEqual(ClientConnectionState.Closed, harness.Protocol.State);
            Assert.AreEqual(new ConnectionClosed(DisconnectReason.ServerError, 123, 4), harness.Host.Closed);
        }

        [TestMethod]
        public void DamagedPacket_IsDropped_WithoutLosingItsKey()
        {
            var harness = new ClientHarness();

            harness.Connect();

            var good = harness.Server.SendMessage(80, UIQueue, new byte[] { 9, 9, 9, 9 });
            var damaged = (byte[])good.Clone();

            damaged[^1] ^= 0xFF;

            Assert.AreEqual(DropReason.BadChecksum, harness.Deliver(damaged));
            Assert.AreEqual(1, harness.Protocol.DatagramsDropped);
            Assert.AreEqual(1, harness.Protocol.ChecksumFailures);
            Assert.IsEmpty(harness.Host.Messages);

            Assert.AreEqual(DropReason.Malformed, harness.Deliver(good.AsSpan(0, good.Length - 1).ToArray()));

            Assert.AreEqual(DropReason.None, harness.Deliver(good));
            Assert.HasCount(1, harness.Host.Messages);
        }

        [TestMethod]
        public void PacketFromAnotherConnection_IsDropped()
        {
            var harness = new ClientHarness();

            harness.Connect();

            harness.Server.Iteration = 3;

            Assert.AreEqual(DropReason.OtherConnection, harness.Deliver(harness.Server.SendMessage(81, UIQueue, new byte[] { 1, 2, 3, 4 })));
            Assert.AreEqual(1, harness.Protocol.DatagramsDropped);
            Assert.IsEmpty(harness.Host.Messages);
        }

        [TestMethod]
        public void EchoResponse_GivesTheRoundTripTime()
        {
            var harness = new ClientHarness();

            harness.Connect();

            Assert.IsNull(harness.Protocol.RoundTripTime);

            // Asked at 1.0, held by the server for 0.25, answered at 2.0
            harness.Now = 2.0;
            harness.Deliver(harness.Server.Send((ref PacketWriter writer) => writer.WriteEchoResponse(1.0f, 0.25f)));

            Assert.AreEqual(0.75f, harness.Protocol.RoundTripTime.Value, 0.0001f);
        }

        [TestMethod]
        public void EchoRequest_IsAnsweredOnTheNextPacket_WithHowLongItWaited()
        {
            var harness = new ClientHarness();

            harness.Connect();

            harness.Now = 1.0;
            harness.Deliver(harness.Server.Send((ref PacketWriter writer) => writer.WriteEchoRequest(123.5f)));

            // The answer doesn't go out on its own
            Assert.IsEmpty(harness.Host.Sent);

            harness.AdvanceTo(2.3);

            var sent = harness.Host.TakeSent().Single();

            Assert.AreEqual(PacketHeaderFlags.AckSequence | PacketHeaderFlags.EchoResponse | Encrypted, sent.Flags);
            Assert.AreEqual(2u, sent.Sequence);

            Assert.IsTrue(InboundPacket.TryParse(sent.Data, out var packet));
            Assert.AreEqual(123.5f, packet.EchoResponseTime);
            Assert.AreEqual(sent.Time - 1.0, packet.EchoResponseHoldingTime, 0.001);

            var key = new KeyStream(TestServer.ClientSeed)[2];

            Assert.AreEqual(key, packet.ChecksumKey);

            // A resend keeps the key, drops the acknowledgement, and says how long the answer has been held by then
            harness.Now = 3.0;
            harness.Deliver(harness.Server.SendPlain((ref PacketWriter writer) => writer.WriteRetransmitRequest(new uint[] { 2 })));

            var resent = harness.Host.TakeSent().Single();

            Assert.AreEqual(PacketHeaderFlags.Retransmission | PacketHeaderFlags.EchoResponse | Encrypted, resent.Flags);

            Assert.IsTrue(InboundPacket.TryParse(resent.Data, out var again));
            Assert.AreEqual(key, again.ChecksumKey);
            Assert.AreEqual(123.5f, again.EchoResponseTime);
            Assert.AreEqual(2.0f, again.EchoResponseHoldingTime, 0.001f);
        }

        [TestMethod]
        public void Credentials_ThatCannotFit_AreRefused()
        {
            var host = new FakeClientHost();

            Assert.ThrowsExactly<ArgumentException>(() => new ClientProtocol(host, new string('a', 256), "password"));
            Assert.ThrowsExactly<ArgumentException>(() => new ClientProtocol(host, new string('a', 250), new string('p', 250)));
            Assert.ThrowsExactly<ArgumentException>(() => new ClientProtocol(host, "account", "password", new string('v', 500)));
            Assert.ThrowsExactly<ArgumentNullException>(() => new ClientProtocol(host, "account", "password", null));
        }

        [TestMethod]
        public void ReceivingMessages_AllocatesNothing()
        {
            var host = new CountingHost();
            var server = new TestServer();
            var connection = new ClientProtocol(host, "testaccount", "testpassword");

            connection.Start(0, 1700000000);
            connection.OnDatagram(server.ConnectRequest(), 0);
            connection.OnDatagram(server.Send((ref PacketWriter writer) => writer.WriteTimeSync(TestServer.StartTime)), 0);

            Assert.AreEqual(ClientConnectionState.Connected, connection.State);

            var body = new byte[448];
            var number = 1u;
            var now = 0.0;
            var allocated = 0L;

            // A server that sends two packets every hundredth of a second: a long message in two fragments, and two short ones.
            // Its header counts the seconds, as ACE's does, so the client reports its flow as well. It acknowledges once a second.
            void Run(int rounds)
            {
                for (var round = 0; round < rounds; round++)
                {
                    now += 0.01;
                    server.Interval = (ushort)(1 + now);

                    var first = number++;
                    var second = number++;
                    var third = number++;
                    var ack = round % 100 == 0 ? host.HighestSequence : 0;

                    var one = server.Send((ref PacketWriter writer) => writer.WriteFragment(third, 0x80000000, 2, 0, UIQueue, body));

                    var two = server.Send((ref PacketWriter writer) =>
                    {
                        if (ack != 0)
                            writer.WriteAck(ack);

                        writer.WriteFragment(third, 0x80000000, 2, 1, UIQueue, body.AsSpan(0, 200));
                        writer.WriteFragment(first, 0x80000000, 1, 0, UIQueue, body.AsSpan(0, 60));
                        writer.WriteFragment(second, 0x80000000, 1, 0, WeenieQueue, body.AsSpan(0, 120));
                    });

                    var before = GC.GetAllocatedBytesForCurrentThread();

                    connection.OnDatagram(one, now);
                    connection.OnDatagram(two, now);

                    allocated += GC.GetAllocatedBytesForCurrentThread() - before;
                }
            }

            Run(1000);

            var messages = host.Messages;
            var sent = host.Datagrams;

            allocated = 0;

            Run(4000);

            Assert.AreEqual(4000 * 3, host.Messages - messages);

            // Forty seconds of it: an acknowledgement every two, and the time sync, the echo and the flow reports that ride with them
            Assert.IsGreaterThanOrEqualTo(19, host.Datagrams - sent);
            Assert.AreEqual(0, connection.DatagramsDropped);
            Assert.IsLessThanOrEqualTo(4, connection.UnacknowledgedPackets);
            Assert.AreEqual(0, allocated);
        }

        [TestMethod]
        public void SendingMessages_AllocatesNothing()
        {
            var host = new CountingHost();
            var server = new TestServer();
            var connection = new ClientProtocol(host, "testaccount", "testpassword");

            connection.Start(0, 1700000000);
            connection.OnDatagram(server.ConnectRequest(), 0);
            connection.OnDatagram(server.Send((ref PacketWriter writer) => writer.WriteTimeSync(TestServer.StartTime)), 0);

            Assert.AreEqual(ClientConnectionState.Connected, connection.State);

            var body = new byte[1500];
            var now = 0.0;
            var allocated = 0L;

            // A client that sends three messages every tenth of a second, one of them long enough for four fragments.
            // The server acknowledges twice a second, and its header counts the seconds.
            void Run(int rounds)
            {
                for (var round = 0; round < rounds; round++)
                {
                    now += 0.1;
                    server.Interval = (ushort)(1 + now);

                    var ack = round % 5 == 0 ? host.HighestSequence : 0;
                    var acknowledgement = ack != 0 ? server.Send((ref PacketWriter writer) => writer.WriteAck(ack)) : null;

                    var before = GC.GetAllocatedBytesForCurrentThread();

                    if (acknowledgement != null)
                        connection.OnDatagram(acknowledgement, now);

                    connection.Send((GameMessageGroup)WeenieQueue, body.AsSpan(0, 60));
                    connection.Send((GameMessageGroup)WeenieQueue, body.AsSpan(0, 24));
                    connection.Send((GameMessageGroup)LoginQueue, body);
                    connection.Update(now);

                    allocated += GC.GetAllocatedBytesForCurrentThread() - before;
                }
            }

            Run(700);

            var sent = host.Datagrams;

            allocated = 0;

            Run(3000);

            // Four fragments of the long message, in four packets at the least
            Assert.IsGreaterThanOrEqualTo(3000 * 4, host.Datagrams - sent);
            Assert.AreEqual(0, connection.DatagramsDropped);
            Assert.AreEqual(0, connection.PacketsResent);
            Assert.IsLessThanOrEqualTo(40, connection.UnacknowledgedPackets);
            Assert.AreEqual(0, allocated);
        }

        private sealed class CountingHost : IClientProtocolHost
        {
            public int Datagrams;
            public int Messages;
            public long MessageBytes;

            /// <summary>
            /// The highest sequence of the packets that had one of their own
            /// </summary>
            public uint HighestSequence;

            public void SendDatagram(ReadOnlySpan<byte> datagram, ServerPort port)
            {
                Datagrams++;

                var flags = (PacketHeaderFlags)BitConverter.ToUInt32(datagram.Slice(4));

                if ((flags & PacketHeaderFlags.EncryptedChecksum) != 0)
                    HighestSequence = Math.Max(HighestSequence, BitConverter.ToUInt32(datagram));
            }

            public void OnMessage(GameMessageGroup queue, ReadOnlySpan<byte> message)
            {
                Messages++;
                MessageBytes += message.Length;
            }

            public void OnStateChanged(ClientConnectionState state, ConnectionClosed closed)
            {
            }
        }

        private static (uint Sequence, uint Id, ushort Count, ushort Index, ushort Queue, byte[] Data) SingleFragment(SentDatagram datagram)
        {
            return Fragments(datagram).Single();
        }

        private static List<(uint Sequence, uint Id, ushort Count, ushort Index, ushort Queue, byte[] Data)> Fragments(SentDatagram datagram)
        {
            Assert.IsTrue(InboundPacket.TryParse(datagram.Data, out var packet));

            var fragments = new List<(uint, uint, ushort, ushort, ushort, byte[])>();

            foreach (var fragment in packet.GetFragments())
                fragments.Add((fragment.Sequence, fragment.Id, fragment.Count, fragment.Index, fragment.Queue, fragment.Data.ToArray()));

            return fragments;
        }
    }
}
