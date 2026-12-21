using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Threading;

using ACE.Networking.Common;
using ACE.Networking.Common.Packets;
using ACE.Networking.Server;

namespace ACE.Networking.Tests.Server
{
    /// <summary>
    /// An application for a server under test: one host for all of its connections, which sends every message back.
    /// </summary>
    internal sealed class EchoApp : IServerConnectionHost
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();

        public readonly ConcurrentQueue<string> Logins = new ConcurrentQueue<string>();
        public readonly ConcurrentQueue<string> ClientVersions = new ConcurrentQueue<string>();
        public readonly ConcurrentQueue<(ushort ClientId, byte[] Message)> Messages = new ConcurrentQueue<(ushort, byte[])>();
        public readonly ConcurrentQueue<(ushort ClientId, ConnectionCloseReason Reason)> Closed = new ConcurrentQueue<(ushort, ConnectionCloseReason)>();
        public readonly ConcurrentDictionary<ushort, ServerConnection> Connected = new ConcurrentDictionary<ushort, ServerConnection>();

        /// <summary>
        /// What to do with a login request. Without it, every login is accepted.
        /// </summary>
        public Action<ServerConnection> OnLogin;

        /// <summary>
        /// When set, no address gets a connection.
        /// </summary>
        public volatile bool RefuseConnections;

        /// <summary>
        /// When set, sent to each client as soon as it has connected.
        /// </summary>
        public byte[] Greeting;

        public int EchoRequests;

        public double ServerTime => 536068983.5 + clock.Elapsed.TotalSeconds;

        public void OnLoginRequest(ServerConnection connection, in LoginRequestHeader loginRequest)
        {
            Logins.Enqueue(Encoding.ASCII.GetString(loginRequest.Account));
            ClientVersions.Enqueue(Encoding.ASCII.GetString(loginRequest.ClientVersion));

            if (OnLogin != null)
                OnLogin(connection);
            else
                connection.AcceptLogin();
        }

        public void OnConnected(ServerConnection connection)
        {
            Connected[connection.ClientId] = connection;

            if (Greeting != null)
                connection.Send((GameMessageGroup)9, Greeting);
        }

        public void OnMessage(ServerConnection connection, ReadOnlySpan<byte> message)
        {
            Messages.Enqueue((connection.ClientId, message.ToArray()));

            if (message.Length == 4 && message.SequenceEqual("boom"u8))
                throw new InvalidOperationException("A handler that fails");

            connection.Send((GameMessageGroup)9, message);
        }

        public void OnEchoRequest(ServerConnection connection, float clientTime)
        {
            Interlocked.Increment(ref EchoRequests);
        }

        public void OnClosed(ServerConnection connection, ConnectionCloseReason reason)
        {
            Closed.Enqueue((connection.ClientId, reason));
        }
    }
}
