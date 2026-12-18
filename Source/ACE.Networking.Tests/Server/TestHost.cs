using System;
using System.Collections.Generic;
using System.Text;

using ACE.Networking.Common.Packets;
using ACE.Networking.Server;

namespace ACE.Networking.Tests.Server
{
    /// <summary>
    /// Keeps what a connection hands to its host.
    /// </summary>
    internal sealed class TestHost : IServerConnectionHost, IServerConnectionTransport
    {
        public readonly List<byte[]> Datagrams = new List<byte[]>();
        public readonly List<byte[]> Messages = new List<byte[]>();
        public readonly List<string> Logins = new List<string>();
        public readonly List<float> EchoRequests = new List<float>();

        public int Connected;
        public ConnectionCloseReason? Closed;

        /// <summary>
        /// Runs for each message, as a handler would
        /// </summary>
        public Action<byte[]> OnMessageReceived;

        public double ServerTime { get; set; } = 536068983.5;

        public void SendDatagram(ReadOnlySpan<byte> datagram)
        {
            Datagrams.Add(datagram.ToArray());
        }

        public void OnLoginRequest(ServerConnection connection, in LoginRequestHeader loginRequest)
        {
            Logins.Add($"{Encoding.ASCII.GetString(loginRequest.ClientVersion)} {loginRequest.AuthType} {Encoding.ASCII.GetString(loginRequest.Account)} {Encoding.ASCII.GetString(loginRequest.Secret)}");
        }

        public void OnConnected(ServerConnection connection)
        {
            Connected++;
        }

        public void OnMessage(ServerConnection connection, ReadOnlySpan<byte> message)
        {
            var copy = message.ToArray();

            Messages.Add(copy);

            OnMessageReceived?.Invoke(copy);
        }

        public void OnEchoRequest(ServerConnection connection, float clientTime)
        {
            EchoRequests.Add(clientTime);
        }

        public void OnClosed(ServerConnection connection, ConnectionCloseReason reason)
        {
            Closed = reason;
        }

        /// <summary>
        /// Gives the datagrams sent since the last call.
        /// </summary>
        public List<byte[]> TakeDatagrams()
        {
            var taken = new List<byte[]>(Datagrams);

            Datagrams.Clear();

            return taken;
        }
    }
}
