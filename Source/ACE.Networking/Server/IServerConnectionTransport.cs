using System;

namespace ACE.Networking.Server
{
    /// <summary>
    /// The way from a <see cref="ServerConnection"/> to its client.
    /// </summary>
    public interface IServerConnectionTransport
    {
        /// <summary>
        /// Sends a datagram to the client. The span is valid only during the call.
        /// </summary>
        void SendDatagram(ReadOnlySpan<byte> datagram);
    }
}
