using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Client;
using ACE.Networking.Common;
using ACE.Networking.Server;
using ACE.Networking.Tests.Server;

namespace ACE.Networking.Tests.Client
{
    /// <summary>
    /// The client's socket owner against the library's server, over real UDP on this machine.
    /// </summary>
    [TestClass]
    public class ClientConnectionTests
    {
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

        private readonly EchoApp app = new EchoApp();

        [TestMethod]
        public async Task LogsIn_ExchangesMessages_AndLogsOff()
        {
            using var server = LoopbackServer.Start(app, out var port);

            await using var connection = new ClientConnection(Options(port));

            Assert.AreEqual(ClientConnectionState.NotStarted, connection.State);

            await connection.ConnectAsync().WaitAsync(Patience);

            Assert.AreEqual(ClientConnectionState.Connected, connection.State);
            Assert.AreEqual("testaccount", app.Logins.Single());
            Assert.AreEqual("1802", app.ClientVersions.Single());

            var message = new byte[] { 0xC8, 0xF7, 0, 0, 1, 2, 3 };
            var longMessage = new byte[3000];

            new Random(3).NextBytes(longMessage);

            connection.Send(GameMessageGroup.WeenieQueue, message);
            connection.Send(GameMessageGroup.LoginQueue, longMessage);

            var first = await connection.Messages.ReadAsync().AsTask().WaitAsync(Patience);
            var second = await connection.Messages.ReadAsync().AsTask().WaitAsync(Patience);

            // The application under test sends everything back in the UI queue
            Assert.AreEqual(GameMessageGroup.UIQueue, first.Queue);
            Assert.AreEqual(0x0000F7C8u, first.Opcode);
            CollectionAssert.AreEqual(message, first.Data.ToArray());
            CollectionAssert.AreEqual(longMessage, second.Data.ToArray());

            // Messages queued together leave together, in the retail client's order: the first, and then the rest, newest first
            for (byte i = 1; i <= 4; i++)
                connection.Queue(GameMessageGroup.WeenieQueue, new byte[] { i, 0, 0, 0 });

            connection.Flush();

            var order = new List<byte>();

            for (var i = 0; i < 4; i++)
                order.Add((await connection.Messages.ReadAsync().AsTask().WaitAsync(Patience)).Data.Span[0]);

            // The server hands them to its application in the order of their numbers, whatever the order on the wire
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, order);

            var statistics = connection.GetStatistics();

            Assert.AreEqual(0, statistics.DatagramsDropped);
            Assert.AreEqual(0, statistics.ChecksumFailures);
            Assert.AreEqual(0, statistics.PacketsResent);
            Assert.AreEqual(0, statistics.PartialMessages);
            Assert.IsGreaterThan(5, statistics.DatagramsSent);
            Assert.IsGreaterThan(5, statistics.DatagramsReceived);

            connection.LogOff();

            var closed = await connection.Completion.WaitAsync(Patience);

            Assert.AreEqual(DisconnectReason.LoggedOff, closed.Reason);
            Assert.AreEqual(ClientConnectionState.Closed, connection.State);

            // The channel ends with the connection
            Assert.IsFalse(await connection.Messages.WaitToReadAsync().AsTask().WaitAsync(Patience));

            await WaitFor(() => app.Closed.Count == 1, "the server to hear that the client left");

            Assert.AreEqual(ConnectionCloseReason.ClientDisconnected, app.Closed.Single().Reason);
            Assert.ThrowsExactly<InvalidOperationException>(() => connection.Send(GameMessageGroup.WeenieQueue, message));
        }

        [TestMethod]
        public async Task AMessageHandler_TakesEveryMessage_AndTheChannelGetsNone()
        {
            using var server = LoopbackServer.Start(app, out var port);

            // The handler runs on the connection's threads
            var taken = new ConcurrentQueue<(GameMessageGroup Queue, byte[] Data)>();

            await using var connection = new ClientConnection(Options(port, handler: (queue, message) => taken.Enqueue((queue, message.ToArray()))));

            await connection.ConnectAsync().WaitAsync(Patience);

            var message = new byte[] { 0xC8, 0xF7, 0, 0, 1, 2, 3 };
            var longMessage = new byte[3000];

            new Random(5).NextBytes(longMessage);

            connection.Send(GameMessageGroup.WeenieQueue, message);
            connection.Send(GameMessageGroup.LoginQueue, longMessage);

            await WaitFor(() => taken.Count == 2, "both messages to come back");

            var both = taken.ToArray();

            Assert.AreEqual(GameMessageGroup.UIQueue, both[0].Queue);
            CollectionAssert.AreEqual(message, both[0].Data);
            CollectionAssert.AreEqual(longMessage, both[1].Data);

            Assert.IsFalse(connection.Messages.TryRead(out _));

            connection.LogOff();

            await connection.Completion.WaitAsync(Patience);

            // The channel still ends with the connection
            Assert.IsFalse(await connection.Messages.WaitToReadAsync().AsTask().WaitAsync(Patience));
        }

        [TestMethod]
        public async Task AMessageHandler_CanSendAndLogOff_FromInsideItsCall()
        {
            // The server speaks first, so its first message comes in the packet that connects
            app.Greeting = new byte[] { 1, 0, 0, 0 };

            using var server = LoopbackServer.Start(app, out var port);

            var taken = new ConcurrentQueue<byte>();
            ClientConnection connection = null;

            // Each message goes back with its number raised, and the server echoes it, up to the fifth
            ClientMessageHandler handler = (queue, message) =>
            {
                taken.Enqueue(message[0]);

                if (message[0] < 5)
                    connection.Send(GameMessageGroup.WeenieQueue, new byte[] { (byte)(message[0] + 1), 0, 0, 0 });
                else
                    connection.LogOff();
            };

            await using (connection = new ClientConnection(Options(port, handler: handler)))
            {
                await connection.ConnectAsync().WaitAsync(Patience);

                var closed = await connection.Completion.WaitAsync(Patience);

                Assert.AreEqual(DisconnectReason.LoggedOff, closed.Reason);
                CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, taken.ToArray());

                await WaitFor(() => app.Closed.Count == 1, "the server to hear that the client left");

                Assert.AreEqual(ConnectionCloseReason.ClientDisconnected, app.Closed.Single().Reason);
            }
        }

        [TestMethod]
        public async Task AMessageHandler_ThatThrows_LosesOnlyThatMessage()
        {
            using var server = LoopbackServer.Start(app, out var port);

            var log = new ErrorLog();
            var taken = new ConcurrentQueue<byte>();

            ClientMessageHandler handler = (queue, message) =>
            {
                if (message[0] == 1)
                    throw new InvalidOperationException("A handler that fails");

                taken.Enqueue(message[0]);
            };

            await using var connection = new ClientConnection(Options(port, handler: handler), logger: log);

            await connection.ConnectAsync().WaitAsync(Patience);

            connection.Send(GameMessageGroup.WeenieQueue, new byte[] { 1, 0, 0, 0 });
            connection.Send(GameMessageGroup.WeenieQueue, new byte[] { 2, 0, 0, 0 });

            await WaitFor(() => taken.Count == 1, "the message after the one that failed");

            Assert.AreEqual((byte)2, taken.Single());
            Assert.IsInstanceOfType<InvalidOperationException>(log.Errors.Single());
            Assert.AreEqual(ClientConnectionState.Connected, connection.State);
        }

        [TestMethod]
        public async Task OverALossyNetwork_EveryMessageComesBack()
        {
            const int messageCount = 60;

            using var server = LoopbackServer.Start(app, out var port);

            // A fifth of the datagrams is thrown away, each way
            await using var connection = new ClientConnection(Options(port, loss: 0.2));

            await connection.ConnectAsync().WaitAsync(Patience);

            for (var i = 0; i < messageCount; i++)
            {
                var message = new byte[20 + i * 23];

                message[0] = (byte)i;

                connection.Send(GameMessageGroup.WeenieQueue, message);
            }

            var back = new HashSet<byte>();

            while (back.Count < messageCount)
            {
                var message = await connection.Messages.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(120));

                Assert.HasCount(20 + message.Data.Span[0] * 23, message.Data.ToArray());
                Assert.IsTrue(back.Add(message.Data.Span[0]));
            }

            // The server's application saw them in the order in which they were sent
            CollectionAssert.AreEqual(Enumerable.Range(0, messageCount).ToArray(), app.Messages.Select(entry => (int)entry.Message[0]).ToArray());

            var statistics = connection.GetStatistics();

            Assert.IsGreaterThan(0, statistics.SimulatedLosses);
            Assert.AreEqual(0, statistics.ChecksumFailures);

            Console.WriteLine($"{messageCount} messages each way at 20% loss: {statistics.DatagramsSent} datagrams sent, {statistics.DatagramsReceived} received, "
                + $"{statistics.SimulatedLosses} thrown away, {statistics.PacketsResent} sent again by the client, {app.Connected.Values.Single().PacketsResent} by the server");
        }

        [TestMethod]
        public async Task Connect_CanBeCancelled()
        {
            // Nobody listens there
            using var server = LoopbackServer.Start(app, out var port);

            server.Stop();

            await using var connection = new ClientConnection(Options(port));

            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

            await Assert.ThrowsAsync<OperationCanceledException>(() => connection.ConnectAsync(cancellation.Token).WaitAsync(Patience));

            var closed = await connection.Completion.WaitAsync(Patience);

            Assert.AreEqual(DisconnectReason.LoggedOff, closed.Reason);
            Assert.AreEqual(ClientConnectionState.Closed, connection.State);

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => connection.ConnectAsync());
        }

        [TestMethod]
        public async Task SimulatedLoss_OfEverything_LetsNothingOut()
        {
            using var server = LoopbackServer.Start(app, out var port);

            await using var connection = new ClientConnection(Options(port, loss: 1));

            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

            await Assert.ThrowsAsync<OperationCanceledException>(() => connection.ConnectAsync(cancellation.Token).WaitAsync(Patience));

            Assert.AreEqual(0, server.DatagramsReceived);
            Assert.IsGreaterThanOrEqualTo(1, connection.GetStatistics().SimulatedLosses);
        }

        [TestMethod]
        public async Task LogsIn_WithTheClientVersionOfItsOptions()
        {
            using var server = LoopbackServer.Start(app, out var port);

            var options = new ClientConnectionOptions { Host = "127.0.0.1", Port = port, Account = "testaccount", Password = "testpassword", ClientVersion = "c119" };

            await using var connection = new ClientConnection(options);

            await connection.ConnectAsync().WaitAsync(Patience);

            Assert.AreEqual("c119", app.ClientVersions.Single());
        }

        [TestMethod]
        public async Task TheServersClock_IsNullUntilTheServerGivesItsTime()
        {
            using var server = LoopbackServer.Start(app, out var port);

            await using var connection = new ClientConnection(Options(port));

            Assert.IsNull(connection.ServerTime);

            await connection.ConnectAsync().WaitAsync(Patience);
            await WaitFor(() => connection.ServerTime != null, "the server's time");

            Assert.AreEqual(app.ServerTime, connection.ServerTime.Value, 5.0);
        }

        [TestMethod]
        public async Task Send_BeforeConnecting_IsRefused()
        {
            await using var connection = new ClientConnection(Options(9000));

            Assert.ThrowsExactly<InvalidOperationException>(() => connection.Send(GameMessageGroup.WeenieQueue, new byte[] { 1, 2, 3, 4 }));

            // Nothing was queued, so there is nothing to send
            connection.Flush();
        }

        [TestMethod]
        public void Options_AreChecked()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new ClientConnection(null));
            Assert.ThrowsExactly<ArgumentException>(() => new ClientConnection(new ClientConnectionOptions { Host = "", Account = "a", Password = "p" }));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ClientConnection(new ClientConnectionOptions { Host = "127.0.0.1", Port = 65535, Account = "a", Password = "p" }));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ClientConnection(new ClientConnectionOptions { Host = "127.0.0.1", Account = "a", Password = "p", SimulatedPacketLoss = 1.5 }));
            Assert.ThrowsExactly<ArgumentException>(() => new ClientConnection(new ClientConnectionOptions { Host = "127.0.0.1", Account = new string('a', 256), Password = "p" }));
            Assert.ThrowsExactly<ArgumentNullException>(() => new ClientConnection(new ClientConnectionOptions { Host = "127.0.0.1", Account = "a", Password = "p", ClientVersion = null }));
        }

        private static ClientConnectionOptions Options(int port, double loss = 0, ClientMessageHandler handler = null)
        {
            return new ClientConnectionOptions { Host = "127.0.0.1", Port = port, Account = "testaccount", Password = "testpassword", SimulatedPacketLoss = loss, MessageHandler = handler };
        }

        private sealed class ErrorLog : ILogger
        {
            public readonly ConcurrentQueue<Exception> Errors = new ConcurrentQueue<Exception>();

            public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            {
                if (logLevel == LogLevel.Error)
                    Errors.Enqueue(exception);
            }
        }

        private static async Task WaitFor(Func<bool> condition, string what)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();

            while (!condition())
            {
                if (clock.Elapsed > Patience)
                    Assert.Fail($"Waited {Patience.TotalSeconds:F0} seconds for {what}.");

                await Task.Delay(1);
            }
        }
    }
}
