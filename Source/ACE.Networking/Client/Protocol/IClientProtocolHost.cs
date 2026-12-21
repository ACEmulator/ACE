using System;

using ACE.Networking.Common;

namespace ACE.Networking.Client.Protocol
{
    /// <summary>
    /// What a <see cref="ClientProtocol"/> needs from its owner, and what it tells it.<para />
    /// The calls come from inside the connection's own calls. The spans are valid only during the call.
    /// </summary>
    public interface IClientProtocolHost
    {
        void SendDatagram(ReadOnlySpan<byte> datagram, ServerPort port);

        /// <summary>
        /// A whole message from the server, in the order in which the messages were completed.
        /// </summary>
        /// <param name="queue">The queue that the server sent it for</param>
        void OnMessage(GameMessageGroup queue, ReadOnlySpan<byte> message);

        /// <param name="closed">Meaningful only when <paramref name="state"/> is <see cref="ClientConnectionState.Closed"/></param>
        void OnStateChanged(ClientConnectionState state, ConnectionClosed closed);
    }
}
