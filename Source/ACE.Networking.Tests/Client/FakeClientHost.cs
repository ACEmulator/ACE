using System;
using System.Collections.Generic;

using ACE.Networking.Client;
using ACE.Networking.Client.Protocol;
using ACE.Networking.Common;

namespace ACE.Networking.Tests.Client
{
    /// <summary>
    /// Keeps what the client's protocol hands to its host.
    /// </summary>
    internal sealed class FakeClientHost : IClientProtocolHost
    {
        public readonly List<SentDatagram> Sent = new List<SentDatagram>();
        public readonly List<(ushort Queue, byte[] Data)> Messages = new List<(ushort, byte[])>();
        public readonly List<ClientConnectionState> States = new List<ClientConnectionState>();

        public double Now;
        public ConnectionClosed Closed;

        public void SendDatagram(ReadOnlySpan<byte> datagram, ServerPort port)
        {
            Sent.Add(new SentDatagram { Data = datagram.ToArray(), Port = port, Time = Now });
        }

        public void OnMessage(GameMessageGroup queue, ReadOnlySpan<byte> message)
        {
            Messages.Add(((ushort)queue, message.ToArray()));
        }

        public void OnStateChanged(ClientConnectionState state, ConnectionClosed closed)
        {
            States.Add(state);

            if (state == ClientConnectionState.Closed)
                Closed = closed;
        }

        /// <summary>
        /// Gives the datagrams sent since the last call.
        /// </summary>
        public SentDatagram[] TakeSent()
        {
            var taken = Sent.ToArray();

            Sent.Clear();

            return taken;
        }
    }
}
