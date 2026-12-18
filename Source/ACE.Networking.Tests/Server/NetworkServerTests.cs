using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Client;
using ACE.Networking.Common;
using ACE.Networking.Common.Packets;
using ACE.Networking.Server;

namespace ACE.Networking.Tests.Server
{
    /// <summary>
    /// A server on two real UDP ports of this machine, with clients that run the library's client protocol on sockets of their own.
    /// </summary>
    [TestClass]
    public class NetworkServerTests
    {
        private readonly EchoApp app = new EchoApp();

        private int port;

        [TestMethod]
        public void AClientLogsIn_AndMessagesGoBothWays()
        {
            using var server = StartServer();
            using var client = new UdpTestClient(port);

            client.Start();

            WaitFor(() => client.State == ClientConnectionState.Connected, "the client to connect");

            Assert.AreEqual("testaccount", app.Logins.Single());
            Assert.AreEqual(1, server.ConnectionCount);
            Assert.HasCount(1, app.Connected);

            var message = new byte[] { 0xC8, 0xF7, 0, 0, 1, 2, 3 };
            var longMessage = new byte[1500];

            new Random(1).NextBytes(longMessage);

            client.Send((GameMessageGroup)3, message);
            client.Send((GameMessageGroup)4, longMessage);

            WaitFor(() => client.MessageCount == 2, "the two messages to come back");

            CollectionAssert.AreEqual(message, app.Messages.ElementAt(0).Message);
            CollectionAssert.AreEqual(longMessage, app.Messages.ElementAt(1).Message);

            var back = client.GetMessages();

            CollectionAssert.AreEqual(message, back[0]);
            CollectionAssert.AreEqual(longMessage, back[1]);

            // The connect request comes from the first port. From the client's answer on, the server sends from the second.
            var sourcePorts = client.GetSourcePorts();

            Assert.AreEqual(port, sourcePorts[0]);
            Assert.IsGreaterThanOrEqualTo(3, sourcePorts.Length);
            Assert.IsTrue(sourcePorts.Skip(1).All(sourcePort => sourcePort == port + 1), string.Join(" ", sourcePorts));

            Assert.AreEqual(0, server.DatagramsDropped);
            Assert.AreEqual(0, server.SendErrors);

            client.LogOff();

            WaitFor(() => app.Closed.Count == 1, "the server to hear that the client left");

            Assert.AreEqual(ConnectionCloseReason.ClientDisconnected, app.Closed.Single().Reason);

            WaitFor(() => server.ConnectionCount == 0, "the connection to be cleared away");
        }

        [TestMethod]
        public void ManyClients_EachGetItsOwnMessagesBack()
        {
            const int clientCount = 40;
            const int messageCount = 25;

            using var server = StartServer();

            var clients = new List<UdpTestClient>();

            try
            {
                for (var i = 0; i < clientCount; i++)
                {
                    clients.Add(new UdpTestClient(port, $"account{i}"));
                    clients[i].Start();
                }

                var clock = Stopwatch.StartNew();

                WaitFor(() => clients.All(client => client.State == ClientConnectionState.Connected), "the clients to connect");

                var connected = clock.Elapsed.TotalSeconds;

                Assert.AreEqual(clientCount, server.ConnectionCount);
                Assert.HasCount(clientCount, app.Connected);
                Assert.HasCount(clientCount, app.Logins.Distinct().ToList());

                // Every client sends from a thread of its own, at the same time as the others
                Parallel.For(0, clientCount, new ParallelOptions { MaxDegreeOfParallelism = clientCount }, i =>
                {
                    for (var j = 0; j < messageCount; j++)
                        clients[i].Send((GameMessageGroup)(1 + j % 11), Message(i, j));
                });

                WaitFor(() => clients.All(client => client.MessageCount == messageCount), "the messages to come back");

                Console.WriteLine($"{clientCount} clients connected in {connected:F3} s, {clientCount * messageCount} messages back after {clock.Elapsed.TotalSeconds:F3} s; "
                    + $"the server received {server.DatagramsReceived:N0} datagrams and sent {app.Connected.Values.Sum(connection => connection.PacketsSent):N0}, "
                    + $"{app.Connected.Values.Sum(connection => connection.PacketsResent):N0} of them again; the clients sent {clients.Sum(client => client.PacketsResent):N0} again");

                for (var i = 0; i < clientCount; i++)
                {
                    var back = clients[i].GetMessages().OrderBy(message => message[1]).ToArray();

                    for (var j = 0; j < messageCount; j++)
                        CollectionAssert.AreEqual(Message(i, j), back[j], $"client {i}, message {j}");
                }

                // What a client sent reached the application in the order in which the client sent it
                foreach (var group in app.Messages.GroupBy(entry => entry.ClientId))
                    CollectionAssert.AreEqual(Enumerable.Range(0, messageCount).ToArray(), group.Select(entry => (int)entry.Message[1]).ToArray());

                foreach (var client in clients)
                    client.LogOff();

                WaitFor(() => server.ConnectionCount == 0, "the connections to be cleared away");

                Assert.HasCount(clientCount, app.Closed);
                Assert.AreEqual(0, server.DatagramsDropped);
            }
            finally
            {
                foreach (var client in clients)
                    client.Dispose();
            }
        }

        [TestMethod]
        public void ALoginRequest_CanBeLeftUnanswered()
        {
            using var server = StartServer();
            using var client = new UdpTestClient(port);

            app.RefuseConnections = true;

            client.Start();

            WaitFor(() => server.ConnectionsRefused == 1, "the login request to arrive");

            Assert.AreEqual(0, server.ConnectionCount);
            Assert.IsEmpty(app.Logins);
            Assert.AreEqual(ClientConnectionState.LoggingIn, client.State);
        }

        [TestMethod]
        public void AFullServer_LeavesTheLoginRequestUnanswered()
        {
            using var server = StartServer(options => options.MaxConnections = 1);
            using var first = new UdpTestClient(port, "first");
            using var second = new UdpTestClient(port, "second");

            first.Start();

            WaitFor(() => first.State == ClientConnectionState.Connected, "the first client to connect");

            second.Start();

            WaitFor(() => server.ConnectionsRefused == 1, "the second login request to arrive");

            Assert.AreEqual(1, server.ConnectionCount);
            Assert.AreEqual("first", app.Logins.Single());
            Assert.AreEqual(ClientConnectionState.LoggingIn, second.State);

            // The first client leaves, and the second one's next login request, two seconds after its first, gets the place
            first.LogOff();

            WaitFor(() => second.State == ClientConnectionState.Connected, "the second client to connect");

            Assert.AreEqual(1, server.ConnectionCount);
        }

        [TestMethod]
        public void AFullServer_TellsTheClientWhy_WhenTheApplicationHasAHostForThat()
        {
            var reason = new byte[] { 0x59, 0xF6, 0, 0, 4, 0, 0, 0 };
            var refusals = RefusalApp(reason);

            using var server = StartServer(options => options.MaxConnections = 1, refusals);
            using var first = new UdpTestClient(port, "first");
            using var second = new UdpTestClient(port, "second");

            first.Start();

            WaitFor(() => first.State == ClientConnectionState.Connected, "the first client to connect");

            second.Start();

            WaitFor(() => second.MessageCount == 1, "the reason to arrive");

            CollectionAssert.AreEqual(reason, second.GetMessages()[0]);

            Assert.AreEqual(1, server.ConnectionsRefused);
            Assert.AreEqual(1, server.ConnectionCount);
            Assert.AreEqual("first", app.Logins.Single());
            Assert.AreEqual("second", refusals.Logins.Single());
            Assert.AreEqual(ConnectionCloseReason.ClosedByServer, refusals.Closed.Single().Reason);

            // The connection that answered is in nobody's way: the first client goes on as before
            first.Send((GameMessageGroup)3, Message(1, 1));

            WaitFor(() => first.MessageCount == 1, "the first client's message to come back");

            CollectionAssert.AreEqual(Message(1, 1), first.GetMessages()[0]);
            Assert.AreEqual(1, server.ConnectionCount);
        }

        [TestMethod]
        public void AnAddressThatGetsNoConnection_IsToldWhy_WhenTheApplicationHasAHostForThat()
        {
            var reason = new byte[] { 0x59, 0xF6, 0, 0, 4, 0, 0, 0 };
            var refusals = RefusalApp(reason);

            using var server = StartServer(refusalHost: refusals);
            using var client = new UdpTestClient(port);

            app.RefuseConnections = true;

            client.Start();

            WaitFor(() => client.MessageCount == 1, "the reason to arrive");

            CollectionAssert.AreEqual(reason, client.GetMessages()[0]);

            Assert.AreEqual(1, server.ConnectionsRefused);
            Assert.AreEqual(0, server.ConnectionCount);
            Assert.IsEmpty(app.Logins);
            Assert.HasCount(1, refusals.Closed);
        }

        /// <summary>
        /// The connection that hands a refused login request to the host ends there, whatever the host does with it.
        /// </summary>
        [TestMethod]
        public void ARefusalHostThatDoesNothing_LeavesTheLoginRequestUnanswered()
        {
            var refusals = new EchoApp { OnLogin = connection => { } };

            using var server = StartServer(refusalHost: refusals);
            using var client = new UdpTestClient(port);

            app.RefuseConnections = true;

            client.Start();

            WaitFor(() => refusals.Closed.Count == 1, "the login request to arrive");

            Assert.AreEqual(ConnectionCloseReason.ClosedByServer, refusals.Closed.Single().Reason);
            Assert.AreEqual(0, server.ConnectionCount);
            Assert.AreEqual(ClientConnectionState.LoggingIn, client.State);
        }

        [TestMethod]
        public void ALoginThatIsTurnedDown_GetsItsReason()
        {
            var reason = new byte[] { 0x59, 0xF6, 0, 0, 4, 0, 0, 0 };

            app.OnLogin = connection =>
            {
                connection.AcceptLogin();
                connection.Send((GameMessageGroup)4, reason);
                connection.Close();
            };

            using var server = StartServer();
            using var client = new UdpTestClient(port);

            client.Start();

            WaitFor(() => client.MessageCount == 1, "the reason to arrive");

            CollectionAssert.AreEqual(reason, client.GetMessages()[0]);

            WaitFor(() => server.ConnectionCount == 0, "the connection to be cleared away");

            Assert.AreEqual(ConnectionCloseReason.ClosedByServer, app.Closed.Single().Reason);
        }

        [TestMethod]
        public void PacketsFromAnotherAddress_AreNotTaken()
        {
            using var server = StartServer();
            using var client = new UdpTestClient(port);

            client.Start();

            WaitFor(() => client.State == ClientConnectionState.Connected, "the client to connect");

            // What a client sends to leave: its id, and nothing that needs a key
            var datagram = new byte[WireFormat.HeaderSize];
            var writer = new PacketWriter(datagram);

            writer.WriteDisconnect();
            writer.Finish(sequence: 0, app.Connected.Keys.Single(), time: 0, iteration: 1);

            using (var other = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                other.SendTo(datagram, new IPEndPoint(IPAddress.Loopback, port));

            WaitFor(() => server.DatagramsDropped == 1, "the stranger's datagram to arrive");

            Assert.IsEmpty(app.Closed);
            Assert.AreEqual(1, server.ConnectionCount);

            // The same bytes from the client's own address
            client.SendRaw(datagram);

            WaitFor(() => app.Closed.Count == 1, "the client's datagram to arrive");

            Assert.AreEqual(ConnectionCloseReason.ClientDisconnected, app.Closed.Single().Reason);
        }

        [TestMethod]
        public void AHostThatFails_DoesNotEndTheReceiving()
        {
            using var server = StartServer();
            using var client = new UdpTestClient(port);

            client.Start();

            WaitFor(() => client.State == ClientConnectionState.Connected, "the client to connect");

            client.Send((GameMessageGroup)3, "boom"u8.ToArray());
            client.Send((GameMessageGroup)3, new byte[] { 1, 2, 3, 4, 5 });

            WaitFor(() => client.MessageCount == 1, "the second message to come back");

            Assert.HasCount(2, app.Messages);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, client.GetMessages()[0]);
        }

        [TestMethod]
        public void ALoginThatNobodyAccepts_IsTimedOut()
        {
            app.OnLogin = connection => { };

            using var server = StartServer(options => options.Connection.HandshakeTimeout = 0.2);
            using var client = new UdpTestClient(port);

            client.Start();

            WaitFor(() => app.Closed.Count == 1, "the connection to time out");

            Assert.AreEqual(ConnectionCloseReason.TimedOut, app.Closed.Single().Reason);

            WaitFor(() => server.ConnectionCount == 0, "the connection to be cleared away");
        }

        [TestMethod]
        public void ALoginRequestWithAWrongChecksum_GivesItsPlaceBack()
        {
            using var server = StartServer(options =>
            {
                options.MaxConnections = 1;
                options.Connection.HandshakeTimeout = 0.5;
            });

            var datagram = new TestClient().LoginRequest("stranger", "password");

            datagram[8] ^= 0x55;

            using (var other = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                other.SendTo(datagram, new IPEndPoint(IPAddress.Loopback, port));

            // It took the only place. No valid packet follows, and the place must not stay taken.
            WaitFor(() => app.Closed.Count == 1, "the connection without a valid packet to time out");

            Assert.AreEqual(ConnectionCloseReason.TimedOut, app.Closed.Single().Reason);
            Assert.IsEmpty(app.Logins);

            WaitFor(() => server.ConnectionCount == 0, "the connection to be cleared away");

            using var client = new UdpTestClient(port);

            client.Start();

            WaitFor(() => client.State == ClientConnectionState.Connected, "the client to connect");

            Assert.AreEqual(0, server.ConnectionsRefused);
        }

        [TestMethod]
        public void Stop_EndsTheThreadsAndFreesThePorts()
        {
            var server = StartServer();

            using (var client = new UdpTestClient(port))
            {
                client.Start();

                WaitFor(() => client.State == ClientConnectionState.Connected, "the client to connect");
            }

            var stopped = Task.Run(server.Stop);

            Assert.IsTrue(stopped.Wait(TimeSpan.FromSeconds(10)), "Stop did not return");

            // Stopping twice, and disposing after, do nothing more
            server.Stop();
            server.Dispose();

            using var again = new NetworkServer(new NetworkServerOptions { Address = IPAddress.Loopback, Port = port }, endPoint => app);

            again.Start();

            Assert.ThrowsExactly<InvalidOperationException>(again.Start);

            // A port that is taken fails loudly
            using var third = new NetworkServer(new NetworkServerOptions { Address = IPAddress.Loopback, Port = port }, endPoint => app);

            Assert.ThrowsExactly<SocketException>(third.Start);
        }

        private NetworkServer StartServer(Action<NetworkServerOptions> configure = null, IServerConnectionHost refusalHost = null)
        {
            return LoopbackServer.Start(app, out port, configure, refusalHost);
        }

        /// <summary>
        /// A host that turns every login down with a message
        /// </summary>
        private static EchoApp RefusalApp(byte[] reason)
        {
            return new EchoApp
            {
                OnLogin = connection =>
                {
                    connection.AcceptLogin();
                    connection.Send((GameMessageGroup)4, reason);
                    connection.Close();
                }
            };
        }

        private static void WaitFor(Func<bool> condition, string what)
        {
            var clock = Stopwatch.StartNew();

            while (!condition())
            {
                if (clock.Elapsed.TotalSeconds > 20)
                    Assert.Fail($"Waited 20 seconds for {what}.");

                Thread.Sleep(1);
            }
        }

        private static byte[] Message(int client, int number)
        {
            var message = new byte[8 + (client * 31 + number * 17) % 900];

            for (var i = 0; i < message.Length; i++)
                message[i] = (byte)(client * 7 + number * 3 + i);

            message[0] = (byte)client;
            message[1] = (byte)number;

            return message;
        }
    }
}
