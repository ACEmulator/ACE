using System;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.Managers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests.Network
{
    [TestClass, DoNotParallelize]
    public class DatagramDestinationTests
    {
        private static Socket Bind()
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            socket.ReceiveTimeout = 2000;
            return socket;
        }

        // Supply bound sockets without starting ACE's asynchronous receive loop.
        private static ConnectionListener Listener(Socket socket)
        {
            // SocketManager pairs listeners by shared host instance.
            var endpoint = new IPEndPoint(IPAddress.Loopback, ((IPEndPoint)socket.LocalEndPoint).Port);
            var listener = new ConnectionListener(IPAddress.Loopback, (uint)endpoint.Port);
            typeof(ConnectionListener).GetProperty(nameof(listener.Socket)).SetValue(listener, socket);
            typeof(ConnectionListener).GetProperty(nameof(listener.ListenerEndpoint)).SetValue(listener, endpoint);
            return listener;
        }

        private static Session CreateSession(Socket initial, Socket outbound, Socket first)
        {
            var listeners = typeof(SocketManager).GetField("listeners", BindingFlags.NonPublic | BindingFlags.Static);
            var saved = listeners.GetValue(null);
            Session session;
            try
            {
                listeners.SetValue(null, new[] { Listener(outbound) });
                session = new Session(Listener(initial), (IPEndPoint)first.LocalEndPoint, 1, 1);
            }
            finally
            {
                listeners.SetValue(null, saved);
            }
            return session;
        }

        private sealed class TestMessage : GameMessage
        {
            public TestMessage(GameMessageGroup group, int id) : base(GameMessageOpcode.Motion, group)
            {
                Writer.Write(id);
            }
        }

        [TestMethod]
        public void ThrottledGroupsStayPendingUntilTheirOwnSwap()
        {
            using var sender = Bind();
            using var outbound = Bind();
            using var receiver = Bind();
            var network = CreateSession(sender, outbound, receiver).Network;
            const BindingFlags fields = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(NetworkSession).GetField("sendAck", fields).SetValue(network, false);
            var nextSend = typeof(NetworkSession).GetField("nextSend", fields);
            nextSend.SetValue(network, DateTime.MaxValue);
            for (int i = 1; i < (int)GameMessageGroup.QueueMax; i++)
                network.EnqueueSend(new TestMessage((GameMessageGroup)i, i));

            network.Update();
            Assert.AreEqual(0, receiver.Available);

            var buffer = new byte[512];
            for (int i = 1; i < (int)GameMessageGroup.QueueMax; i++)
            {
                nextSend.SetValue(network, DateTime.MinValue);
                network.Update();
                Assert.AreEqual(44, receiver.Receive(buffer));
                Assert.AreEqual(i, (int)BitConverter.ToUInt16(buffer, 34));
                Assert.AreEqual(i, BitConverter.ToInt32(buffer, 40));
            }

            // A group that has drained must wake again, including with a spare bundle.
            nextSend.SetValue(network, DateTime.MinValue);
            network.EnqueueSend(new TestMessage(GameMessageGroup.SmartboxQueue, 42));
            network.Update();
            Assert.AreEqual(44, receiver.Receive(buffer));
            Assert.AreEqual(42, BitConverter.ToInt32(buffer, 40));
            Assert.AreEqual(0, receiver.Available);
        }

        [TestMethod]
        public void RepeatedSendsFollowClientAndServerPortChanges()
        {
            using var initial = Bind();
            using var outbound = Bind();
            using var first = Bind();
            using var second = Bind();
            var session = CreateSession(initial, outbound, first);
            var send = typeof(NetworkSession).GetMethod("SendPacketRaw", BindingFlags.NonPublic | BindingFlags.Instance)
                .CreateDelegate<Action<ReadOnlySpan<byte>>>(session.Network);
            var packet = new ServerPacket();
            packet.Header.Flags = PacketHeaderFlags.AckSequence;
            var expected = new byte[512];
            packet.CreateReadyToSendPacket(expected, out var size);

            void Check(Socket source, Socket receiver)
            {
                send(expected.AsSpan(0, size));
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                var buffer = new byte[512];
                var length = receiver.ReceiveFrom(buffer, ref from);
                Assert.AreEqual(source.LocalEndPoint, from);
                CollectionAssert.AreEqual(expected[..size], buffer[..length]);
            }

            Check(initial, first);
            Check(initial, first);
            var target = new IPEndPoint(IPAddress.Loopback, ((IPEndPoint)second.LocalEndPoint).Port);
            session.SetS2CEndpoint(target);
            Check(outbound, second);
            Check(outbound, second);
            target.Port = ((IPEndPoint)first.LocalEndPoint).Port;
            Check(outbound, first);
            session.SetS2CEndpoint((IPEndPoint)second.LocalEndPoint);
            Check(outbound, second);
        }
    }
}
