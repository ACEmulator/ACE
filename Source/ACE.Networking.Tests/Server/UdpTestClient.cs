using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

using ACE.Networking.Client;
using ACE.Networking.Client.Protocol;
using ACE.Networking.Common;

namespace ACE.Networking.Tests.Server
{
    /// <summary>
    /// A client for a server under test: the client's protocol on a socket of this machine, with a thread of its own.
    /// </summary>
    internal sealed class UdpTestClient : IClientProtocolHost, IDisposable
    {
        private readonly Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        private readonly SocketAddress primary;
        private readonly SocketAddress secondary;

        private readonly Lock gate = new Lock();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Thread thread;

        private readonly ClientProtocol protocol;
        private readonly List<byte[]> messages = new List<byte[]>();
        private readonly List<int> sourcePorts = new List<int>();

        private volatile bool stopping;

        public UdpTestClient(int serverPort, string account = "testaccount")
        {
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));

            primary = new IPEndPoint(IPAddress.Loopback, serverPort).Serialize();
            secondary = new IPEndPoint(IPAddress.Loopback, serverPort + 1).Serialize();

            protocol = new ClientProtocol(this, account, "testpassword");

            thread = new Thread(Run) { IsBackground = true, Name = "Test client" };
        }

        public ConnectionClosed Closed { get; private set; }

        public ClientConnectionState State
        {
            get
            {
                lock (gate)
                    return protocol.State;
            }
        }

        public int MessageCount
        {
            get
            {
                lock (gate)
                    return messages.Count;
            }
        }

        public float? RoundTripTime
        {
            get
            {
                lock (gate)
                    return protocol.RoundTripTime;
            }
        }

        public long PacketsResent
        {
            get
            {
                lock (gate)
                    return protocol.PacketsResent;
            }
        }

        private double Now => clock.Elapsed.TotalSeconds;

        public void Start()
        {
            lock (gate)
                protocol.Start(Now, 1700000000);

            thread.Start();
        }

        public void Send(GameMessageGroup queue, byte[] message)
        {
            lock (gate)
            {
                protocol.Send(queue, message);
                protocol.Update(Now);
            }
        }

        /// <summary>
        /// Sends a datagram as it is, from this client's address to the server's first port.
        /// </summary>
        public void SendRaw(byte[] datagram)
        {
            socket.SendTo(datagram, SocketFlags.None, primary);
        }

        public void LogOff()
        {
            lock (gate)
                protocol.LogOff();
        }

        public byte[][] GetMessages()
        {
            lock (gate)
                return messages.ToArray();
        }

        /// <summary>
        /// The server's port that each datagram came from, in the order of their arrival
        /// </summary>
        public int[] GetSourcePorts()
        {
            lock (gate)
                return sourcePorts.ToArray();
        }

        public void SendDatagram(ReadOnlySpan<byte> datagram, ServerPort port)
        {
            try
            {
                socket.SendTo(datagram, SocketFlags.None, port == ServerPort.Primary ? primary : secondary);
            }
            catch (ObjectDisposedException)
            {
            }
        }

        public void OnMessage(GameMessageGroup queue, ReadOnlySpan<byte> message)
        {
            messages.Add(message.ToArray());
        }

        public void OnStateChanged(ClientConnectionState state, ConnectionClosed closed)
        {
            if (state == ClientConnectionState.Closed)
                Closed = closed;
        }

        public void Dispose()
        {
            stopping = true;

            if (thread.IsAlive)
                thread.Join();

            socket.Dispose();
        }

        private void Run()
        {
            var buffer = new byte[1024];
            var from = new SocketAddress(AddressFamily.InterNetwork);

            while (!stopping)
            {
                if (socket.Poll(1000, SelectMode.SelectRead))
                {
                    int length;

                    try
                    {
                        length = socket.ReceiveFrom(buffer, SocketFlags.None, from);
                    }
                    catch (SocketException)
                    {
                        // Windows, telling that an earlier datagram reached nobody
                        continue;
                    }

                    lock (gate)
                    {
                        // The port is in bytes 2 and 3 of a socket address, high byte first
                        sourcePorts.Add((from.Buffer.Span[2] << 8) | from.Buffer.Span[3]);

                        protocol.OnDatagram(buffer.AsSpan(0, length), Now);
                    }
                }

                lock (gate)
                {
                    if (Now >= protocol.GetNextUpdateTime())
                        protocol.Update(Now);
                }
            }
        }
    }
}
