using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common;
using ACE.Networking.Common.Packets;
using ACE.Networking.Server;

namespace ACE.Networking.Tests.Server
{
    [TestClass]
    public class ServerConnectionTests
    {
        private const ushort ServerId = 0x0B;
        private const ushort ClientId = 0x51;
        private const ulong Cookie = 0x1122334455667788;
        private const uint ServerSeed = 0x540D82BA;
        private const uint ClientSeed = 0x3C6EF372;

        // The tests jump over minutes in which no client would stay silent
        private readonly ServerConnectionOptions options = new ServerConnectionOptions { ReceiveTimeout = 100000 };
        private readonly TestHost host = new TestHost();
        private readonly TestClient client = new TestClient();

        private ServerConnection connection;

        [TestMethod]
        public void Handshake()
        {
            connection = NewConnection();

            Assert.AreEqual(ServerConnectionState.AwaitingLogin, connection.State);

            var loginRequest = client.LoginRequest("testaccount", "testpassword");

            ToServer(loginRequest, now: 1);

            CollectionAssert.AreEqual(new[] { "1802 AccountPassword testaccount testpassword" }, host.Logins);
            Assert.IsEmpty(host.Datagrams);

            // The login is still being looked at: a second request starts nothing
            ToServer(loginRequest, now: 1.5);

            Assert.HasCount(1, host.Logins);

            connection.AcceptLogin();

            Assert.AreEqual(ServerConnectionState.AwaitingConnectResponse, connection.State);

            var connectRequest = host.TakeDatagrams().Single();

            client.Handle(connectRequest);

            Assert.AreEqual(ServerId, client.ServerId);
            Assert.AreEqual(host.ServerTime, client.ConnectRequest.ServerTime);
            Assert.AreEqual(Cookie, client.ConnectRequest.Cookie);
            Assert.AreEqual((uint)ClientId, client.ConnectRequest.NetId);
            Assert.AreEqual(ServerSeed, client.ConnectRequest.ServerSeed);
            Assert.AreEqual(ClientSeed, client.ConnectRequest.ClientSeed);

            // The client asks again when the connect request got lost, and gets the same one
            host.ServerTime += 2;
            ToServer(loginRequest, now: 3);

            CollectionAssert.AreEqual(connectRequest, host.TakeDatagrams().Single());
            Assert.HasCount(1, host.Logins);

            ToServer(client.ConnectResponse(Cookie + 1), now: 3.1);

            Assert.AreEqual(ServerConnectionState.AwaitingConnectResponse, connection.State);

            ToServer(client.ConnectResponse(Cookie), now: 3.2);

            Assert.AreEqual(ServerConnectionState.Connected, connection.State);
            Assert.AreEqual(1, host.Connected);
            Assert.AreEqual(3.2, connection.LastReceiveTime);

            // Once connected, the server tells its time at once, in the first packet with a sequence of its own
            connection.Update(3.3);
            ToClient();

            Assert.AreEqual(1, client.PacketsWithOwnSequence);
            Assert.AreEqual(2u, client.FromServer.Highest);
            CollectionAssert.AreEqual(new[] { host.ServerTime }, client.TimeSyncs);

            // A login request now changes nothing
            ToServer(loginRequest, now: 3.4);
            connection.Update(3.5);

            Assert.IsEmpty(host.Datagrams);
            Assert.HasCount(1, host.Logins);
        }

        [TestMethod]
        public void BeforeTheLoginIsAccepted_NothingButALoginRequestIsTaken()
        {
            connection = NewConnection();

            // The client of another test knows the seeds, as somebody who guessed them would
            Connect();

            var other = new ServerConnection(host, host, options, ServerId, ClientId, Cookie, ServerSeed, ClientSeed);
            var packet = client.MessagePacket(Message(1, 50));

            Assert.IsTrue(InboundPacket.TryParse(packet, out var parsed));

            other.OnPacket(parsed, 1);
            other.Send((GameMessageGroup)9, Message(2, 50));
            other.Update(2);

            Assert.IsEmpty(host.Messages);
            Assert.IsEmpty(host.Datagrams);
            Assert.AreEqual(1, other.ChecksumFailures);
            Assert.ThrowsExactly<InvalidOperationException>(() => connection.AcceptLogin());
        }

        [TestMethod]
        public void ClientMessages_AreHandedOnInOrderAndOnce()
        {
            connection = NewConnection();
            Connect();

            var first = client.MessagePacket(Message(1, 40), Message(2, 60));
            var second = client.MessagePacket(Message(3, 448));
            var large = client.MessagePackets(Message(4, 448 * 3 + 100));
            var last = client.MessagePacket(Message(5, 10));

            // The last packets first, some of them twice, and the first at the end
            ToServer(last, 10);
            ToServer(large[3], 10);
            ToServer(large[1], 10);
            ToServer(large[1], 10);
            ToServer(second, 10);
            ToServer(large[0], 10);
            ToServer(large[2], 10);
            ToServer(last, 10);

            Assert.IsEmpty(host.Messages);

            ToServer(first, 10);
            ToServer(first, 10);

            Assert.HasCount(5, host.Messages);
            CollectionAssert.AreEqual(Message(1, 40), host.Messages[0]);
            CollectionAssert.AreEqual(Message(2, 60), host.Messages[1]);
            CollectionAssert.AreEqual(Message(3, 448), host.Messages[2]);
            CollectionAssert.AreEqual(Message(4, 448 * 3 + 100), host.Messages[3]);
            CollectionAssert.AreEqual(Message(5, 10), host.Messages[4]);

            Assert.AreEqual(3, connection.DuplicatePackets);
            Assert.AreEqual(0, connection.ChecksumFailures);
        }

        [TestMethod]
        public void PacketsWithoutTheirKey_AreDropped()
        {
            connection = NewConnection();
            Connect();

            var packet = client.MessagePacket(Message(1, 40));

            // One bit of the message changed on the way
            var damaged = (byte[])packet.Clone();
            damaged[^1] ^= 0x10;

            ToServer(damaged, 10);

            Assert.IsEmpty(host.Messages);
            Assert.AreEqual(1, connection.ChecksumFailures);

            // The same message under a plain checksum, which anybody can work out
            ToServer(client.Plain((ref PacketWriter writer) => writer.WriteFragment(1, 0x03000000, 1, 0, 3, Message(1, 40))), 10);

            Assert.IsEmpty(host.Messages);
            Assert.AreEqual(1, connection.ChecksumFailures);

            // A sequence out of reach: its key is not worked out
            client.HighestSequenceSent += (uint)options.MaxSequenceGap + 5;
            client.NextMessageSequence = 1;

            ToServer(client.MessagePacket(Message(1, 40)), 10);

            Assert.IsEmpty(host.Messages);
            Assert.AreEqual(2, connection.ChecksumFailures);

            ToServer(packet, 10);

            CollectionAssert.AreEqual(Message(1, 40), host.Messages.Single());
        }

        [TestMethod]
        public void ServerMessages_ShareTheirPacketsAndKeepTheirOrder()
        {
            connection = NewConnection();
            Connect();

            var random = new Random(3);
            var messages = new List<(ushort Queue, byte[] Message)>();

            for (var i = 0; i < 300; i++)
            {
                // Mostly small ones of several queues, and some of many fragments, also of whole fragments exactly
                var length = i % 50 == 7 ? 448 * random.Next(1, 5) : i % 20 == 3 ? random.Next(449, 3000) : random.Next(1, 200);

                messages.Add(((ushort)random.Next(1, 11), Message(i, length)));
            }

            foreach (var (queue, message) in messages)
                connection.Send((GameMessageGroup)queue, message);

            connection.Update(10);

            var datagrams = host.Datagrams.Count;

            ToClient();

            Assert.HasCount(messages.Count, client.Messages);

            for (var i = 0; i < messages.Count; i++)
            {
                // The server numbers its messages from 0
                Assert.AreEqual((uint)i, client.Messages[i].Sequence);
                Assert.AreEqual(messages[i].Queue, client.Messages[i].Queue);
                CollectionAssert.AreEqual(messages[i].Message, client.Messages[i].Message, $"Message {i}");
            }

            // Every packet has its own sequence and key, and no room is wasted that the next fragment would have fitted in
            var bytes = messages.Sum(entry => entry.Message.Length + WireFormat.FragmentHeaderSize * ((entry.Message.Length + WireFormat.MaxFragmentDataSize - 1) / WireFormat.MaxFragmentDataSize));

            Assert.AreEqual(datagrams, client.PacketsWithOwnSequence);
            Assert.AreEqual(0, client.PlainPackets);
            Assert.AreEqual(WireFormat.MaxPayloadSize, client.LargestPayload);
            Assert.IsLessThan(bytes / WireFormat.MaxPayloadSize * 3 / 2, datagrams);

            // They are kept for sending again, with the packet from the handshake that told the server's time
            Assert.AreEqual(datagrams + 1, connection.UnacknowledgedPackets);
        }

        [TestMethod]
        public void MessagesWait_ForTheSendInterval()
        {
            connection = NewConnection();
            Connect();

            connection.Send((GameMessageGroup)9, Message(1, 20));
            connection.Update(10);

            Assert.HasCount(1, host.TakeDatagrams());

            // A message for a queue that the client doesn't have would be lost without a word
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => connection.Send((GameMessageGroup)0, Message(1, 20)));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => connection.Send((GameMessageGroup)12, Message(1, 20)));

            connection.Send((GameMessageGroup)9, Message(2, 20));
            connection.Send((GameMessageGroup)9, Message(3, 20));
            connection.Update(10.004);

            Assert.IsEmpty(host.Datagrams);

            connection.Update(10.005);

            Assert.HasCount(1, host.Datagrams);

            ToClient();

            Assert.HasCount(2, client.Messages);
        }

        [TestMethod]
        public void Acknowledgements()
        {
            connection = NewConnection();
            Connect();
            AcknowledgeAt(9.9);

            for (var i = 0; i < 5; i++)
            {
                connection.Send((GameMessageGroup)9, Message(i, 20));
                connection.Update(10 + i * 0.1);
            }

            ToClient();

            // The first packet was the server's time, number 2
            Assert.AreEqual(7u, client.FromServer.Highest);
            Assert.AreEqual(6, connection.UnacknowledgedPackets);

            // The client acknowledges: every packet below that one is forgotten
            ToServer(client.Plain((ref PacketWriter writer) => writer.WriteAck(6)), 10.5);

            Assert.AreEqual(2, connection.UnacknowledgedPackets);

            // The server acknowledges every two seconds, in a packet of its own when nothing else goes out
            ToServer(client.MessagePacket(Message(1, 20)), 10.6);
            ToServer(client.MessagePacket(Message(2, 20)), 10.7);

            connection.Update(11.8);

            Assert.IsEmpty(host.Datagrams);

            connection.Update(12.0);
            ToClient();

            Assert.AreEqual(1, client.PlainPackets);
            CollectionAssert.AreEqual(new[] { 3u }, client.AcksReceived);
            Assert.AreEqual(7u, client.FromServer.Highest);
            Assert.AreEqual(2, connection.UnacknowledgedPackets);

            // And beside the messages when there are some
            ToServer(client.MessagePacket(Message(3, 20)), 13);
            connection.Send((GameMessageGroup)9, Message(9, 20));
            connection.Update(14.2);
            ToClient();

            Assert.AreEqual(1, client.PlainPackets);
            CollectionAssert.AreEqual(new[] { 3u, 4u }, client.AcksReceived);
            Assert.AreEqual(8u, client.FromServer.Highest);

            // Old packets go when their time is up, acknowledged or not: here the one of 10.3.
            // Those of 10.4 and 14.2 stay, and this update sends one more, with the server's time.
            Assert.AreEqual(3, connection.UnacknowledgedPackets);

            connection.Update(10.35 + options.SentPacketRetention);

            Assert.AreEqual(3, connection.UnacknowledgedPackets);

            ToClient();

            Assert.AreEqual(9u, client.FromServer.Highest);
        }

        /// <summary>
        /// The client forgets every packet below an acknowledged one, so one that is lost must not be covered.
        /// </summary>
        [TestMethod]
        public void AnAcknowledgementThatHasToWait_DoesNotCoverAPacketLostSince()
        {
            connection = NewConnection();
            Connect();
            AcknowledgeAt(9.9);

            ToServer(client.MessagePacket(Message(1, 20)), 10);

            connection.Send((GameMessageGroup)9, Message(9, 20));
            connection.Update(11.899);
            ToClient();

            // The acknowledgement is due, and has to wait for the send interval
            connection.Update(11.901);

            Assert.IsEmpty(host.Datagrams);

            var lost = client.MessagePacket(Message(2, 20));

            ToServer(client.MessagePacket(Message(3, 20)), 11.902);

            connection.Update(11.91);
            ToClient();

            CollectionAssert.AreEqual(new[] { 2u }, client.AcksReceived);

            // So the client can send it again when it is asked to
            connection.Update(13);
            ToClient();

            CollectionAssert.AreEqual(new[] { 3u }, client.RequestedByServer);

            ToServer(client.Outbox.Single(), 13.1);

            Assert.HasCount(3, host.Messages);
            Assert.IsNotNull(lost);
        }

        [TestMethod]
        public void TheClientAsksForPacketsAgain()
        {
            connection = NewConnection();
            Connect();

            for (var i = 0; i < 4; i++)
            {
                connection.Send((GameMessageGroup)9, Message(i, 20 + i));
                connection.Update(10 + i * 0.1);
            }

            // Packets 3 to 6. Number 4 gets lost.
            var datagrams = host.TakeDatagrams();

            client.Handle(datagrams[0]);
            client.Handle(datagrams[2]);
            client.Handle(datagrams[3]);

            Assert.HasCount(3, client.Messages);
            Assert.AreEqual(1, client.FromServer.MissingCount);

            // It asks for that one, and for one that the server never sent
            ToServer(client.Plain((ref PacketWriter writer) => writer.WriteRetransmitRequest(new uint[] { 4, 900 })), 11);

            var again = host.TakeDatagrams().Single();

            Assert.IsTrue(InboundPacket.TryParse(again, out var packet));
            Assert.AreEqual(4u, packet.Sequence);
            Assert.IsTrue(packet.Has(PacketHeaderFlags.Retransmission));
            Assert.AreEqual(1, connection.PacketsResent);

            // But for the flag and the checksum, it is the packet as it was first sent
            var expected = (byte[])datagrams[1].Clone();
            PacketWriter.SetRetransmission(expected);

            CollectionAssert.AreEqual(expected, again);

            client.Handle(again);

            Assert.HasCount(4, client.Messages);
            Assert.AreEqual(0, client.FromServer.MissingCount);
            Assert.AreEqual(1, client.Retransmissions);
            CollectionAssert.AreEqual(Message(1, 21), client.Messages[3].Message);

            // The server says what it can't send again, under a plain checksum
            connection.Update(11.1);
            ToClient();

            CollectionAssert.AreEqual(new[] { 900u }, client.RejectedByServer);
            Assert.AreEqual(1, client.PlainPackets);
        }

        [TestMethod]
        public void TheServerAsksForPacketsAgain()
        {
            connection = NewConnection();
            Connect();
            AcknowledgeAt(9.9);

            var first = client.MessagePacket(Message(1, 20));
            var lost = client.MessagePacket(Message(2, 20));
            var third = client.MessagePacket(Message(3, 20));
            var alsoLost = client.MessagePacket(Message(4, 20));

            ToServer(first, 10);
            ToServer(third, 10.1);

            // A packet with a plain checksum tells the last sequence that the client used, so the server knows of the fourth as well
            ToServer(client.Plain((ref PacketWriter writer) => writer.WriteAck(2)), 10.2);

            Assert.HasCount(1, host.Messages);

            // While packets are missing, the server asks for them, and acknowledges nothing
            connection.Update(10.3);

            Assert.IsEmpty(host.Datagrams);

            connection.Update(11.0);
            ToClient();

            CollectionAssert.AreEqual(new[] { 3u, 5u }, client.RequestedByServer);
            Assert.IsEmpty(client.AcksReceived);
            Assert.AreEqual(1, client.PlainPackets);

            // The client sends one again, and can't send the other
            client.Sent.Remove(5);
            client.RequestedByServer.Clear();
            client.Outbox.Clear();

            connection.Update(12.0);
            ToClient();

            CollectionAssert.AreEqual(new[] { 3u, 5u }, client.RequestedByServer);
            Assert.HasCount(2, client.Outbox);

            foreach (var datagram in client.Outbox)
                ToServer(datagram, 12.1);

            // The second and third message go on. The fourth is gone for good, and the server stops asking.
            Assert.HasCount(3, host.Messages);

            client.RequestedByServer.Clear();

            connection.Update(14.2);
            ToClient();

            Assert.IsEmpty(client.RequestedByServer);
            CollectionAssert.AreEqual(new[] { 5u }, client.AcksReceived);

            Assert.IsNotNull(lost);
            Assert.IsNotNull(alsoLost);
        }

        [TestMethod]
        public void EchoRequest_IsAnsweredWithTheTimeItWasHeld()
        {
            connection = NewConnection();
            Connect();

            ToServer(client.Sequenced((ref PacketWriter writer) => writer.WriteEchoRequest(1234.5f)), 10);

            CollectionAssert.AreEqual(new[] { 1234.5f }, host.EchoRequests);

            connection.Update(10.25);
            ToClient();

            Assert.HasCount(1, client.EchoResponses);
            Assert.AreEqual(1234.5f, client.EchoResponses[0].RequestTime);
            Assert.AreEqual(0.25f, client.EchoResponses[0].HoldingTime, 0.0001f);

            // It goes out once
            connection.Update(10.5);
            ToClient();

            Assert.HasCount(1, client.EchoResponses);
        }

        [TestMethod]
        public void ALoginThatIsNotAccepted_IsTimedOut()
        {
            // No packet yet, so nothing to count from
            connection = NewConnection();
            connection.Update(1000);

            Assert.AreEqual(ServerConnectionState.AwaitingLogin, connection.State);

            // The client asks twice, and the time counts from the second
            ToServer(client.LoginRequest("testaccount", "testpassword"), 1000);
            ToServer(client.LoginRequest("testaccount", "testpassword"), 1002);

            connection.Update(1002 + options.HandshakeTimeout);

            Assert.AreEqual(ServerConnectionState.AwaitingLogin, connection.State);

            connection.Update(1002.1 + options.HandshakeTimeout);

            Assert.AreEqual(ServerConnectionState.Closed, connection.State);
            Assert.AreEqual(ConnectionCloseReason.TimedOut, host.Closed);

            // Accepted after that, as when the account was looked up on another thread: nothing happens
            connection.AcceptLogin();

            Assert.IsEmpty(host.Datagrams);
        }

        [TestMethod]
        public void AConnectionWithoutAValidPacket_IsTimedOut()
        {
            connection = NewConnection();

            // The login request that the connection was made for fails its checksum, so no packet counts
            var loginRequest = client.LoginRequest("testaccount", "testpassword");

            loginRequest[8] ^= 0x55;

            ToServer(loginRequest, 3000);

            Assert.AreEqual(1, connection.ChecksumFailures);
            Assert.IsTrue(double.IsNaN(connection.LastReceiveTime));
            Assert.IsEmpty(host.Logins);

            // The time counts from the connection's first packet
            connection.Update(3000 + options.HandshakeTimeout);

            Assert.AreEqual(ServerConnectionState.AwaitingLogin, connection.State);

            connection.Update(3000.1 + options.HandshakeTimeout);

            Assert.AreEqual(ServerConnectionState.Closed, connection.State);
            Assert.AreEqual(ConnectionCloseReason.TimedOut, host.Closed);
        }

        [TestMethod]
        public void AConnectRequestThatIsNotAnswered_IsTimedOut()
        {
            connection = NewConnection();

            ToServer(client.LoginRequest("testaccount", "testpassword"), 2000);

            connection.AcceptLogin();
            connection.Update(2000 + options.HandshakeTimeout);

            Assert.AreEqual(ServerConnectionState.AwaitingConnectResponse, connection.State);

            connection.Update(2000.1 + options.HandshakeTimeout);

            Assert.AreEqual(ServerConnectionState.Closed, connection.State);
            Assert.AreEqual(ConnectionCloseReason.TimedOut, host.Closed);
        }

        [TestMethod]
        public void ASilentClient_IsTimedOut()
        {
            options.ReceiveTimeout = 60;

            connection = NewConnection();
            Connect();

            // Whatever the client sends counts
            ToServer(client.Plain((ref PacketWriter writer) => writer.WriteAck(2)), 50);

            connection.Update(50 + options.ReceiveTimeout);

            Assert.AreEqual(ServerConnectionState.Connected, connection.State);

            connection.Send((GameMessageGroup)9, Message(1, 50));
            host.Datagrams.Clear();

            connection.Update(50.1 + options.ReceiveTimeout);

            Assert.AreEqual(ServerConnectionState.Closed, connection.State);
            Assert.AreEqual(ConnectionCloseReason.TimedOut, host.Closed);

            // Nobody is there to read what was waiting
            Assert.IsEmpty(host.Datagrams);
        }

        /// <summary>
        /// A client that has started again at the same address and port repeats its login request every two seconds.
        /// </summary>
        [TestMethod]
        public void ALoginRequest_DoesNotKeepAnOpenConnectionAlive()
        {
            options.ReceiveTimeout = 60;

            connection = NewConnection();
            Connect();

            var loginRequest = client.LoginRequest("testaccount", "testpassword");

            for (var now = 4; now <= 62; now += 2)
            {
                ToServer(loginRequest, now);
                connection.Update(now);

                Assert.AreEqual(ServerConnectionState.Connected, connection.State);
            }

            Assert.AreEqual(2, connection.LastReceiveTime);

            connection.Update(62.1);

            Assert.AreEqual(ConnectionCloseReason.TimedOut, host.Closed);
            Assert.IsEmpty(host.Logins);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void TheClientLeaves(bool netError)
        {
            connection = NewConnection();
            Connect();

            connection.Send((GameMessageGroup)9, Message(1, 20));

            ToServer(client.Plain((ref PacketWriter writer) =>
            {
                if (netError)
                    writer.WriteNetErrorDisconnect(1, 2);
                else
                    writer.WriteDisconnect();
            }), 10);

            Assert.AreEqual(ServerConnectionState.Closed, connection.State);
            Assert.AreEqual(netError ? ConnectionCloseReason.ClientNetError : ConnectionCloseReason.ClientDisconnected, host.Closed);

            // Nothing more comes or goes
            connection.Send((GameMessageGroup)9, Message(2, 20));
            connection.Update(11);
            ToServer(client.MessagePacket(Message(1, 20)), 11);

            Assert.IsEmpty(host.Datagrams);
            Assert.IsEmpty(host.Messages);
        }

        [TestMethod]
        public void Close_SendsWhatIsWaiting()
        {
            connection = NewConnection();

            // A login that is turned down: accepted, told why, closed
            ToServer(client.LoginRequest("testaccount", "testpassword"), 1);

            connection.AcceptLogin();
            connection.Send((GameMessageGroup)4, Message(1, 30));
            connection.Close();

            Assert.AreEqual(ServerConnectionState.Closed, connection.State);
            Assert.AreEqual(ConnectionCloseReason.ClosedByServer, host.Closed);

            ToClient();

            Assert.AreEqual(1, client.ConnectRequests);
            CollectionAssert.AreEqual(Message(1, 30), client.Messages.Single().Message);
            Assert.AreEqual((ushort)4, client.Messages.Single().Queue);

            // Closing twice tells the host once
            host.Closed = null;
            connection.Close();

            Assert.IsNull(host.Closed);
        }

        [TestMethod]
        public void AHandlerThatCloses_StopsTheMessagesBehindIt()
        {
            connection = NewConnection();
            Connect();

            host.OnMessageReceived = message =>
            {
                if (message.Length == 60)
                    connection.Close();
            };

            ToServer(client.MessagePacket(Message(1, 40), Message(2, 60), Message(3, 80)), 10);

            Assert.HasCount(2, host.Messages);
            Assert.AreEqual(ConnectionCloseReason.ClosedByServer, host.Closed);
        }

        [TestMethod]
        public void TooMuchHeld_ClosesTheConnection()
        {
            options.MaxMessageFragments = 4;
            connection = NewConnection();
            Connect();

            // The first fragment of a message that says it has five
            ToServer(client.Sequenced((ref PacketWriter writer) => writer.WriteFragment(1, 0x03000000, count: 5, index: 0, queue: 3, Message(1, 448))), 10);

            Assert.AreEqual(ServerConnectionState.Closed, connection.State);
            Assert.AreEqual(ConnectionCloseReason.TooMuchHeld, host.Closed);
        }

        [TestMethod]
        public void EarlyMessagesOverTheLimit_CloseTheConnection()
        {
            options.MaxHeldMessageBytes = 1000;
            connection = NewConnection();
            Connect();

            // The first message never comes
            client.NextMessageSequence = 2;

            ToServer(client.MessagePacket(Message(2, 400)), 10);
            ToServer(client.MessagePacket(Message(3, 400)), 10);

            Assert.AreEqual(ServerConnectionState.Connected, connection.State);

            ToServer(client.MessagePacket(Message(4, 400)), 10);

            Assert.AreEqual(ConnectionCloseReason.TooMuchHeld, host.Closed);
            Assert.IsEmpty(host.Messages);
        }

        [TestMethod]
        public void EarlyMessagesWithoutBytes_CloseTheConnectionOverTheirLimit()
        {
            options.MaxHeldMessages = 40;
            connection = NewConnection();
            Connect();

            // The first message never comes
            client.NextMessageSequence = 2;

            var empty = Enumerable.Repeat(Array.Empty<byte>(), 20).ToArray();

            ToServer(client.MessagePacket(empty), 10);
            ToServer(client.MessagePacket(empty), 10);

            Assert.AreEqual(ServerConnectionState.Connected, connection.State);

            ToServer(client.MessagePacket(empty), 10);

            Assert.AreEqual(ConnectionCloseReason.TooMuchHeld, host.Closed);
        }

        /// <summary>
        /// Both sides send messages over a network that loses, repeats and delays packets. Every message arrives, once, and the client's in their order.
        /// </summary>
        [TestMethod]
        [DataRow(1, 0.02)]
        [DataRow(2, 0.10)]
        [DataRow(3, 0.25)]
        public void OverABadNetwork_EveryMessageArrives(int seed, double loss)
        {
            var random = new Random(seed);

            connection = NewConnection();
            Connect();

            var toServer = new List<(double Time, byte[] Datagram)>();
            var toClient = new List<(double Time, byte[] Datagram)>();

            var fromClient = new List<byte[]>();
            var fromServer = new List<byte[]>();

            void Carry(List<(double, byte[])> wire, byte[] datagram, double now, bool lossy)
            {
                if (lossy && random.NextDouble() < loss)
                    return;

                wire.Add((now + random.NextDouble() * 0.25, datagram));

                if (lossy && random.NextDouble() < 0.05)
                    wire.Add((now + random.NextDouble() * 0.25, datagram));
            }

            var now = 100.0;

            // Three minutes of traffic, and then time for the last packets to be asked for and sent again
            for (var step = 0; step < 30000; step++, now += 0.01)
            {
                var sending = step < 18000;
                var lossy = step < 24000;

                if (sending && random.Next(4) == 0)
                {
                    var message = Message(fromServer.Count, random.Next(12) == 0 ? random.Next(449, 2500) : random.Next(1, 300));

                    fromServer.Add(message);
                    connection.Send((GameMessageGroup)random.Next(1, 11), message);
                }

                if (sending && random.Next(6) == 0)
                {
                    var message = Message(fromClient.Count, random.Next(12) == 0 ? random.Next(449, 2500) : random.Next(1, 300));

                    fromClient.Add(message);

                    foreach (var datagram in client.MessagePackets(message))
                        Carry(toServer, datagram, now, lossy);
                }

                connection.Update(now);

                foreach (var datagram in host.TakeDatagrams())
                    Carry(toClient, datagram, now, lossy);

                var tick = client.Tick(now);

                if (tick != null)
                    Carry(toServer, tick, now, lossy);

                foreach (var (_, datagram) in Due(toServer, now))
                    ToServer(datagram, now);

                foreach (var (_, datagram) in Due(toClient, now))
                    client.Handle(datagram);

                foreach (var datagram in client.Outbox)
                    Carry(toServer, datagram, now, lossy);

                client.Outbox.Clear();
            }

            Assert.AreEqual(ServerConnectionState.Connected, connection.State);
            Assert.IsGreaterThan(2000, fromServer.Count);
            Assert.IsGreaterThan(2000, fromClient.Count);

            // The client's messages, in their order
            Assert.HasCount(fromClient.Count, host.Messages);

            for (var i = 0; i < fromClient.Count; i++)
                CollectionAssert.AreEqual(fromClient[i], host.Messages[i], $"The client's message {i + 1}");

            // The server's messages, each one once. A client takes them as they are completed.
            Assert.HasCount(fromServer.Count, client.Messages);

            foreach (var (sequence, _, message) in client.Messages)
                CollectionAssert.AreEqual(fromServer[(int)sequence], message, $"The server's message {sequence}");

            Assert.HasCount(fromServer.Count, client.Messages.Select(entry => entry.Sequence).Distinct());

            // Nothing is left waiting on either side
            Assert.AreEqual(0, client.FromServer.MissingCount);
            Assert.IsLessThanOrEqualTo(1, connection.UnacknowledgedPackets);
            Assert.IsLessThanOrEqualTo(1, client.Sent.Count);
            Assert.AreEqual(0, connection.ChecksumFailures);

            // The comparison is worth something only when packets really went missing both ways
            Assert.IsGreaterThan(10, connection.PacketsResent);
            Assert.IsGreaterThan(10, client.RequestedByServer.Count);

            Console.WriteLine($"loss {loss:P0}: {fromServer.Count} messages from the server in {connection.PacketsSent} packets, {connection.PacketsResent} sent again; " +
                $"{fromClient.Count} messages from the client, {client.RequestedByServer.Count} packets asked for again, {connection.DuplicatePackets} second copies");

            static List<(double, byte[])> Due(List<(double Time, byte[] Datagram)> wire, double now)
            {
                var due = wire.Where(entry => entry.Time <= now).OrderBy(entry => entry.Time).ToList();

                wire.RemoveAll(entry => entry.Time <= now);

                return due;
            }
        }

        /// <summary>
        /// Send can be called from any thread, while the connection is being updated on another.
        /// </summary>
        [TestMethod]
        public void Send_FromManyThreads_LosesNothing()
        {
            const int threads = 4;
            const int messagesPerThread = 5000;

            connection = NewConnection();
            Connect();

            var senders = new List<Thread>();

            for (var t = 0; t < threads; t++)
            {
                var thread = t;

                senders.Add(new Thread(() =>
                {
                    var message = new byte[40];

                    for (var i = 0; i < messagesPerThread; i++)
                    {
                        BinaryPrimitives.WriteInt32LittleEndian(message, thread);
                        BinaryPrimitives.WriteInt32LittleEndian(message.AsSpan(4), i);
                        message.AsSpan(8).Fill((byte)(thread * 50 + i));

                        connection.Send((GameMessageGroup)9, message.AsSpan(0, 8 + i % 33));
                    }
                }));
            }

            foreach (var sender in senders)
                sender.Start();

            var now = 10.0;

            while (senders.Any(sender => sender.IsAlive))
            {
                connection.Update(now += 0.01);
                ToClient();
            }

            connection.Update(now += 0.01);
            ToClient();

            Assert.HasCount(threads * messagesPerThread, client.Messages);

            // Each thread's messages are whole, and in the order in which it sent them
            var next = new int[threads];

            foreach (var (_, _, message) in client.Messages)
            {
                var thread = BinaryPrimitives.ReadInt32LittleEndian(message);
                var i = BinaryPrimitives.ReadInt32LittleEndian(message.AsSpan(4));

                Assert.AreEqual(next[thread]++, i);
                Assert.HasCount(8 + i % 33, message);

                foreach (var filler in message.AsSpan(8))
                    Assert.AreEqual((byte)(thread * 50 + i), filler);
            }
        }

        /// <summary>
        /// Packets in, messages out and in, acknowledgements both ways: once its buffers have their size, a connection takes no memory from the heap.
        /// </summary>
        [TestMethod]
        public void ASteadyConnection_AllocatesNothing()
        {
            const int warmUp = 300;
            const int measured = 2000;

            var counting = new CountingHost();
            var steady = new ServerConnection(counting, counting, options, ServerId, ClientId, Cookie, ServerSeed, ClientSeed);

            Assert.IsTrue(InboundPacket.TryParse(client.LoginRequest("testaccount", "testpassword"), out var packet));
            steady.OnPacket(packet, 1);
            steady.AcceptLogin();
            client.Handle(counting.LastDatagram.ToArray());

            Assert.IsTrue(InboundPacket.TryParse(client.ConnectResponse(Cookie), out packet));
            steady.OnPacket(packet, 2);
            steady.Update(2);

            // The client's packets are made beforehand: two messages each, and the acknowledgement of what the server has sent by then, one packet in each round
            var fromClient = new List<byte[]>();

            for (var round = 0; round < warmUp + measured; round++)
            {
                var acknowledged = (uint)(2 + round);
                var number = round;

                fromClient.Add(client.Sequenced((ref PacketWriter writer) =>
                {
                    writer.WriteAck(acknowledged);
                    writer.WriteFragment(client.NextMessageSequence++, 0x03000000, 1, 0, 3, Message(number, 40));
                    writer.WriteFragment(client.NextMessageSequence++, 0x03000000, 1, 0, 3, Message(number, 90));
                }));
            }

            var toClient = new[] { Message(1, 30), Message(2, 120), Message(3, 60) };
            var now = 10.0;

            for (var round = 0; round < warmUp; round++)
                Round(steady, fromClient[round], toClient, ref now);

            var datagrams = counting.Datagrams;
            var messages = counting.Messages;

            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var round = warmUp; round < warmUp + measured; round++)
                Round(steady, fromClient[round], toClient, ref now);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);

            // It did the work: every message came through, and went out, and the packets were acknowledged
            Assert.AreEqual(2 * measured, counting.Messages - messages);
            Assert.IsGreaterThanOrEqualTo(measured, counting.Datagrams - datagrams);
            Assert.IsLessThanOrEqualTo(2, steady.UnacknowledgedPackets);
            Assert.AreEqual(0, steady.ChecksumFailures);
            Assert.AreEqual(0, steady.DuplicatePackets);

            static void Round(ServerConnection connection, byte[] datagram, byte[][] toClient, ref double now)
            {
                if (InboundPacket.TryParse(datagram, out var packet))
                    connection.OnPacket(packet, now);

                connection.Send((GameMessageGroup)9, toClient[0]);
                connection.Send((GameMessageGroup)10, toClient[1]);
                connection.Send((GameMessageGroup)3, toClient[2]);

                now += 0.01;

                connection.Update(now);
            }
        }

        /// <summary>
        /// A host that keeps nothing but counts and the last datagram, so that it takes no memory itself.
        /// </summary>
        [TestMethod]
        public void TheBuffersOfABurst_AreGivenBackWithinAMinute()
        {
            connection = NewConnection();
            Connect();

            // What a client gets as it enters the world, and more: 300,000 bytes at once
            for (var i = 0; i < 300; i++)
                connection.Send((GameMessageGroup)9, Message(i, 1000));

            connection.Update(10);
            ToClient();

            Assert.HasCount(300, client.Messages);
            Assert.IsGreaterThan(600000, connection.BufferBytes);

            // Then a small message a second, each acknowledged
            for (var now = 11; now <= 75; now++)
            {
                ToServer(client.Plain((ref PacketWriter writer) => writer.WriteAck(client.FromServer.Highest)), now - 0.5);

                connection.Send((GameMessageGroup)9, Message(now, 20));
                connection.Update(now);
                ToClient();

                if (now < 30)
                    Assert.IsGreaterThan(600000, connection.BufferBytes, $"at {now}");
            }

            Assert.HasCount(365, client.Messages);
            // An acknowledgement leaves the packet that it names, and the last packet has none yet
            Assert.AreEqual(2, connection.UnacknowledgedPackets);
            Assert.IsLessThanOrEqualTo(options.RetainedSentBytes + 2 * options.RetainedSendQueueBytes, connection.BufferBytes);
        }

        /// <summary>
        /// What the rounds of <see cref="NetworkServer"/> cost for connections with nothing to send: a figure, and no allocation.
        /// </summary>
        [TestMethod]
        public void IdleConnections_CostLittleToUpdate()
        {
            const int count = 1000;
            const int rounds = 2000;

            var counting = new CountingHost();
            var idleOptions = new ServerConnectionOptions { MinSendInterval = 0, ReceiveTimeout = 100000 };
            var connections = new ServerConnection[count];

            for (var i = 0; i < count; i++)
            {
                var idleClient = new TestClient();

                connections[i] = new ServerConnection(counting, counting, idleOptions, ServerId, ClientId, Cookie, ServerSeed, ClientSeed);

                Assert.IsTrue(InboundPacket.TryParse(idleClient.LoginRequest("testaccount", "testpassword"), out var login));

                connections[i].OnPacket(login, 1);
                connections[i].AcceptLogin();

                Assert.IsTrue(InboundPacket.TryParse(idleClient.ConnectResponse(Cookie), out var response));

                connections[i].OnPacket(response, 1);

                Assert.AreEqual(ServerConnectionState.Connected, connections[i].State);
            }

            var now = 2.0;

            void Run(int times)
            {
                for (var round = 0; round < times; round++)
                {
                    now += 0.005;

                    foreach (var connection in connections)
                        connection.Update(now);
                }
            }

            Run(200);

            var sentBefore = counting.Datagrams;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var before = GC.GetAllocatedBytesForCurrentThread();

            Run(rounds);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            var seconds = clock.Elapsed.TotalSeconds;

            // Ten seconds of the server's clock: each connection acknowledged five times, and nothing else
            Console.WriteLine($"{count} idle connections: {seconds / rounds * 1e6:F1} us a round, {seconds / rounds / count * 1e9:F1} ns a connection; "
                + $"{counting.Datagrams - sentBefore:N0} datagrams in {rounds:N0} rounds; at 200 rounds a second that is {seconds / rounds * 200 * 100:F2}% of one core");

            Assert.AreEqual(0, allocated);
        }

        private sealed class CountingHost : IServerConnectionHost, IServerConnectionTransport
        {
            private readonly byte[] lastDatagram = new byte[WireFormat.MaxDatagramSize];
            private int lastLength;

            public int Datagrams;
            public int Messages;

            public double ServerTime => 536068983.5;

            public ReadOnlySpan<byte> LastDatagram => lastDatagram.AsSpan(0, lastLength);

            public void SendDatagram(ReadOnlySpan<byte> datagram)
            {
                datagram.CopyTo(lastDatagram);
                lastLength = datagram.Length;

                Datagrams++;
            }

            public void OnMessage(ServerConnection connection, ReadOnlySpan<byte> message)
            {
                Messages++;
            }

            public void OnLoginRequest(ServerConnection connection, in LoginRequestHeader loginRequest)
            {
            }

            public void OnConnected(ServerConnection connection)
            {
            }

            public void OnEchoRequest(ServerConnection connection, float clientTime)
            {
            }

            public void OnClosed(ServerConnection connection, ConnectionCloseReason reason)
            {
            }
        }

        private ServerConnection NewConnection()
        {
            return new ServerConnection(host, host, options, ServerId, ClientId, Cookie, ServerSeed, ClientSeed);
        }

        /// <summary>
        /// The handshake, and the server's first packet, which tells its time.
        /// </summary>
        private void Connect()
        {
            ToServer(client.LoginRequest("testaccount", "testpassword"), 1);

            connection.AcceptLogin();
            ToClient();

            ToServer(client.ConnectResponse(client.ConnectRequest.Cookie), 2);

            connection.Update(2);
            ToClient();

            Assert.AreEqual(ServerConnectionState.Connected, connection.State);
            Assert.AreEqual(2u, client.FromServer.Highest);

            host.Logins.Clear();
            client.PacketsWithOwnSequence = 0;
        }

        /// <summary>
        /// Lets the server's first acknowledgement go out, so that the test knows when the next one is due.
        /// </summary>
        private void AcknowledgeAt(double now)
        {
            connection.Update(now);
            ToClient();

            CollectionAssert.AreEqual(new[] { 1u }, client.AcksReceived);

            client.AcksReceived.Clear();
            client.PlainPackets = 0;
        }

        private void ToServer(byte[] datagram, double now)
        {
            Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet));

            connection.OnPacket(packet, now);
        }

        private void ToClient()
        {
            foreach (var datagram in host.TakeDatagrams())
                client.Handle(datagram);
        }

        private static byte[] Message(int number, int length)
        {
            var message = new byte[length];

            for (var i = 0; i < length; i++)
                message[i] = (byte)(number * 13 + i * 7 + length);

            return message;
        }
    }
}
