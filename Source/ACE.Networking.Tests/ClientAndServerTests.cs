using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Client;
using ACE.Networking.Client.Protocol;
using ACE.Networking.Common;
using ACE.Networking.Common.Packets;
using ACE.Networking.Server;
using ACE.Networking.Tests.Client;
using ACE.Networking.Tests.Server;

namespace ACE.Networking.Tests
{
    /// <summary>
    /// The library's client role against its server role, over a network that the test plays.
    /// Each side has a clock of its own.
    /// </summary>
    [TestClass]
    public class ClientAndServerTests
    {
        private const double Step = 0.01;

        private const double ClientClock = 50.0;
        private const double ServerClock = 7000.0;
        private const double ServerTime = 536068983.5;

        private readonly FakeClientHost clientHost = new FakeClientHost();
        private readonly TestHost serverHost = new TestHost();

        private readonly List<(double Time, byte[] Datagram)> toServer = new List<(double, byte[])>();
        private readonly List<(double Time, byte[] Datagram)> toClient = new List<(double, byte[])>();

        private ClientProtocol client;
        private ServerConnection server;

        private Random random;
        private double loss;
        private double duplicates;
        private double maxDelay;

        /// <summary>
        /// Seconds since the test began
        /// </summary>
        private double time;

        private int carriedToServer;
        private int carriedToClient;

        [TestMethod]
        public void TheHandshake_AndAMessageEachWay()
        {
            Start(seed: 1, loss: 0, duplicates: 0, maxDelay: 0.02);

            RunUntil(() => client.State == ClientConnectionState.Connected && server.State == ServerConnectionState.Connected, 5);

            Assert.HasCount(1, serverHost.Logins);
            Assert.AreEqual("1802 AccountPassword testaccount testpassword", serverHost.Logins[0]);
            Assert.AreEqual(1, serverHost.Connected);

            CollectionAssert.AreEqual(new[] { ClientConnectionState.LoggingIn, ClientConnectionState.Connecting, ClientConnectionState.Connected }, clientHost.States);

            client.Send((GameMessageGroup)4, new byte[] { 0xC8, 0xF7, 0, 0 });
            server.Send((GameMessageGroup)9, new byte[] { 0x58, 0xF6, 0, 0, 1 });

            Run(1);

            CollectionAssert.AreEqual(new byte[] { 0xC8, 0xF7, 0, 0 }, serverHost.Messages.Single());

            Assert.AreEqual((ushort)GameMessageGroup.UIQueue, clientHost.Messages.Single().Queue);
            CollectionAssert.AreEqual(new byte[] { 0x58, 0xF6, 0, 0, 1 }, clientHost.Messages.Single().Data);

            // The client asks for an echo with its first time sync, and the answer measures the two trips
            Run(8);

            Assert.IsNotEmpty(serverHost.EchoRequests);
            Assert.IsNotNull(client.RoundTripTime);
            Assert.IsTrue(client.RoundTripTime > 0 && client.RoundTripTime < 0.1, client.RoundTripTime.ToString());

            Assert.AreEqual(0, client.ChecksumFailures);
            Assert.AreEqual(0, server.ChecksumFailures);
            Assert.AreEqual(0, client.PacketsResent);
            Assert.AreEqual(0, server.PacketsResent);

            // Both sides let go of what the other has acknowledged
            Assert.IsLessThanOrEqualTo(2, client.UnacknowledgedPackets);
            Assert.IsLessThanOrEqualTo(2, server.UnacknowledgedPackets);

            client.LogOff();

            Run(1);

            Assert.AreEqual(ClientConnectionState.Closed, client.State);
            Assert.AreEqual(DisconnectReason.LoggedOff, clientHost.Closed.Reason);
            Assert.AreEqual(ServerConnectionState.Closed, server.State);
            Assert.AreEqual(ConnectionCloseReason.ClientDisconnected, serverHost.Closed);
        }

        [TestMethod]
        public void TheHandshake_GetsThroughABadNetwork()
        {
            for (var seed = 1; seed <= 200; seed++)
            {
                clientHost.Sent.Clear();
                clientHost.States.Clear();
                serverHost.Datagrams.Clear();
                serverHost.Logins.Clear();
                toServer.Clear();
                toClient.Clear();

                Start(seed, loss: 0.4, duplicates: 0.1, maxDelay: 0.3);

                // Twenty login requests, two seconds apart: all of them lost has a chance of one in a hundred million
                RunUntil(() => client.State == ClientConnectionState.Connected && server.State == ServerConnectionState.Connected, 60, $"seed {seed}");

                Assert.HasCount(1, serverHost.Logins, $"seed {seed}");
            }
        }

        [TestMethod]
        [DataRow(1, 0.02, 0.25)]
        [DataRow(2, 0.10, 0.25)]
        [DataRow(3, 0.25, 0.25)]
        [DataRow(4, 0.02, 0.0)]
        public void OverABadNetwork_EveryMessageArrives(int seed, double loss, double maxDelay)
        {
            // With a delay, packets overtake each other all the time. Without one, they are lost but stay in order.
            Start(seed, loss, duplicates: 0.05, maxDelay);

            RunUntil(() => client.State == ClientConnectionState.Connected && server.State == ServerConnectionState.Connected, 60);

            var fromClient = new List<byte[]>();
            var fromServer = new List<byte[]>();

            // Three minutes of traffic
            for (var step = 0; step < 18000; step++)
            {
                if (random.Next(4) == 0)
                {
                    var message = Message(fromServer.Count, random.Next(12) == 0 ? random.Next(449, 2500) : random.Next(4, 300));

                    fromServer.Add(message);
                    server.Send((GameMessageGroup)random.Next(1, 12), message);
                }

                // A client's messages come in bursts, several within one frame
                if (random.Next(12) == 0)
                {
                    for (var i = random.Next(1, 5); i > 0; i--)
                    {
                        var message = Message(fromClient.Count, random.Next(12) == 0 ? random.Next(449, 2500) : random.Next(4, 300));

                        fromClient.Add(message);
                        client.Send((GameMessageGroup)random.Next(1, 12), message);
                    }
                }

                RunStep();
            }

            // A minute more of the bad network, and then a good one, for the last packets to be asked for and sent again
            Run(60);

            this.loss = 0;
            duplicates = 0;

            Run(60);

            Assert.AreEqual(ClientConnectionState.Connected, client.State);
            Assert.AreEqual(ServerConnectionState.Connected, server.State);
            Assert.IsGreaterThan(2000, fromServer.Count);
            Assert.IsGreaterThan(2000, fromClient.Count);

            // The server hands on the client's messages in the order that the client numbered them
            Assert.HasCount(fromClient.Count, serverHost.Messages);

            for (var i = 0; i < fromClient.Count; i++)
                CollectionAssert.AreEqual(fromClient[i], serverHost.Messages[i], $"client message {i}");

            // The client hands each message on as soon as it is whole, so later ones overtake those that wait for a packet
            Assert.HasCount(fromServer.Count, clientHost.Messages);

            var received = clientHost.Messages.Select(message => message.Data).OrderBy(Number).ToList();

            for (var i = 0; i < fromServer.Count; i++)
                CollectionAssert.AreEqual(fromServer[i], received[i], $"server message {i}");

            var overtaken = 0;

            for (var i = 1; i < clientHost.Messages.Count; i++)
            {
                if (Number(clientHost.Messages[i].Data) < Number(clientHost.Messages[i - 1].Data))
                    overtaken++;
            }

            Assert.AreEqual(0, client.PartialMessages);
            Assert.AreEqual(0, client.ChecksumFailures);
            Assert.AreEqual(0, server.ChecksumFailures);

            // Each side keeps the packet that was acknowledged last and those sent since, a handful.
            // Packets that were never let go of would be dozens after the quiet minute.
            Assert.IsLessThanOrEqualTo(8, client.UnacknowledgedPackets);
            Assert.IsLessThanOrEqualTo(8, server.UnacknowledgedPackets);

            Assert.IsNotNull(client.RoundTripTime);
            Assert.IsTrue(client.RoundTripTime > 0 && client.RoundTripTime < 0.6, client.RoundTripTime.ToString());

            Console.WriteLine($"loss {loss:P0}, delay up to {maxDelay:F2} s: server {fromServer.Count:N0} messages in {server.PacketsSent:N0} packets, {server.PacketsResent:N0} sent again, {carriedToClient:N0} datagrams arrived; "
                + $"client {fromClient.Count:N0} messages in {client.DatagramsSent:N0} datagrams, {client.PacketsResent:N0} sent again, {carriedToServer:N0} arrived, {client.DatagramsDropped:N0} dropped by the client; "
                + $"{overtaken:N0} server messages overtaken");
        }

        private void Start(int seed, double loss, double duplicates, double maxDelay)
        {
            random = new Random(seed);

            this.loss = loss;
            this.duplicates = duplicates;
            this.maxDelay = maxDelay;

            time = 0;

            client = new ClientProtocol(clientHost, "testaccount", "testpassword");
            server = new ServerConnection(serverHost, serverHost, new ServerConnectionOptions(), serverId: 0x0B, clientId: 0x51, cookie: 0x1122334455667788, serverSeed: 0x540D82BA, clientSeed: 0x34A75CAF);

            serverHost.ServerTime = ServerTime;

            clientHost.Now = ClientClock;
            client.Start(ClientClock, 1700000000);
        }

        private void Run(double seconds)
        {
            for (var steps = (int)Math.Round(seconds / Step); steps > 0; steps--)
                RunStep();
        }

        private void RunUntil(Func<bool> done, double seconds, string message = null)
        {
            for (var steps = (int)Math.Round(seconds / Step); steps > 0 && !done(); steps--)
                RunStep();

            Assert.IsTrue(done(), message);
        }

        /// <summary>
        /// One hundredth of a second: both sides do what is due, and the network carries what they send.
        /// </summary>
        private void RunStep()
        {
            time += Step;

            var clientNow = ClientClock + time;
            var serverNow = ServerClock + time;

            clientHost.Now = clientNow;
            serverHost.ServerTime = ServerTime + time;

            // A client runs when something is due, as its owner would wake it, and once a frame while it has something to send
            if (clientNow >= client.GetNextUpdateTime() || client.State == ClientConnectionState.Connected)
                client.Update(clientNow);

            foreach (var (_, datagram) in Due(toClient))
            {
                carriedToClient++;
                client.OnDatagram(datagram, clientNow);
            }

            // Both of the server's ports lead to the one connection
            foreach (var sent in clientHost.TakeSent())
                Carry(toServer, sent.Data);

            foreach (var (_, datagram) in Due(toServer))
            {
                carriedToServer++;

                Assert.IsTrue(InboundPacket.TryParse(datagram, out var packet));

                server.OnPacket(packet, serverNow);
            }

            if (server.State == ServerConnectionState.AwaitingLogin && serverHost.Logins.Count > 0)
                server.AcceptLogin();

            if (server.State != ServerConnectionState.Closed)
                server.Update(serverNow);

            foreach (var datagram in serverHost.TakeDatagrams())
                Carry(toClient, datagram);
        }

        private void Carry(List<(double, byte[])> wire, byte[] datagram)
        {
            if (random.NextDouble() < loss)
                return;

            wire.Add((time + random.NextDouble() * maxDelay, datagram));

            if (random.NextDouble() < duplicates)
                wire.Add((time + random.NextDouble() * maxDelay, datagram));
        }

        private List<(double Time, byte[] Datagram)> Due(List<(double Time, byte[] Datagram)> wire)
        {
            var due = wire.Where(entry => entry.Time <= time).OrderBy(entry => entry.Time).ToList();

            wire.RemoveAll(entry => entry.Time <= time);

            return due;
        }

        private static byte[] Message(int number, int length)
        {
            var message = new byte[length];

            for (var i = 4; i < length; i++)
                message[i] = (byte)(number * 13 + i * 7 + length);

            BitConverter.TryWriteBytes(message, number);

            return message;
        }

        private static int Number(byte[] message)
        {
            return BitConverter.ToInt32(message, 0);
        }
    }
}
