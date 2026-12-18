using System;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Client;
using ACE.Networking.Client.Protocol;
using ACE.Networking.Common;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Client
{
    /// <summary>
    /// The client's protocol on a test clock, against a server that the test plays.
    /// </summary>
    internal sealed class ClientHarness
    {
        /// <summary>
        /// How far past a due time the clock is moved
        /// </summary>
        public const double Slack = 0.001;

        public const string Account = "testaccount";
        public const string Password = "testpassword";
        public const uint UnixTime = 1700000000;

        public readonly FakeClientHost Host = new FakeClientHost();
        public readonly TestServer Server = new TestServer();
        public readonly ClientProtocol Protocol;

        public double Now;

        public ClientHarness()
        {
            Protocol = new ClientProtocol(Host, Account, Password);
        }

        public void Start()
        {
            Host.Now = Now;
            Protocol.Start(Now, UnixTime);
        }

        public DropReason Deliver(byte[] datagram)
        {
            Host.Now = Now;

            return Protocol.OnDatagram(datagram, Now);
        }

        public void Send(byte[] message, ushort queue)
        {
            Host.Now = Now;
            Protocol.Send((GameMessageGroup)queue, message);
            Protocol.Update(Now);
        }

        /// <summary>
        /// Moves the clock to <paramref name="time"/>, and runs every update that falls due on the way.
        /// </summary>
        public void AdvanceTo(double time)
        {
            while (true)
            {
                var next = Protocol.GetNextUpdateTime() + Slack;

                if (next > time)
                    break;

                Now = Math.Max(Now, next);
                Host.Now = Now;
                Protocol.Update(Now);
            }

            Now = time;
            Host.Now = Now;
        }

        /// <summary>
        /// Logs in and connects, as far as the server's first packet, and forgets what was sent on the way.
        /// The first packet carries the server's time, as the first packet of a retail server and of ACE does.
        /// </summary>
        public void Connect()
        {
            Start();
            Deliver(Server.ConnectRequest());

            Now = 0.25;

            var time = TestServer.StartTime + Now;

            Deliver(Server.Send((ref PacketWriter writer) => writer.WriteTimeSync(time)));

            Assert.AreEqual(ClientConnectionState.Connected, Protocol.State);

            Host.TakeSent();
        }
    }
}
