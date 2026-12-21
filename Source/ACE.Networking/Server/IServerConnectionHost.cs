using System;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Server
{
    /// <summary>
    /// The application's side of a <see cref="ServerConnection"/>: it has the game's clock, and it is told what the client does.
    /// One host can serve one connection or many.<para />
    /// The calls come from inside the connection's own calls, on their threads, one at a time for a connection.
    /// The connection is locked meanwhile: a host that waits there for another thread that is calling into the same connection never returns.<para />
    /// The spans are valid only during the call.
    /// </summary>
    public interface IServerConnectionHost
    {
        /// <summary>
        /// The server's clock in seconds, which the clients set their game time by
        /// </summary>
        double ServerTime { get; }

        /// <summary>
        /// The client asks to log in. <see cref="ServerConnection.AcceptLogin"/> answers it, at any later time, from any thread.
        /// </summary>
        void OnLoginRequest(ServerConnection connection, in LoginRequestHeader loginRequest);

        /// <summary>
        /// The client has answered the connect request.
        /// </summary>
        void OnConnected(ServerConnection connection);

        /// <summary>
        /// A whole message from the client. The messages come in the order in which the client numbered them, each one once.
        /// </summary>
        void OnMessage(ServerConnection connection, ReadOnlySpan<byte> message);

        /// <summary>
        /// The client asked for an echo, with its own clock in seconds. The connection answers it.
        /// </summary>
        void OnEchoRequest(ServerConnection connection, float clientTime);

        void OnClosed(ServerConnection connection, ConnectionCloseReason reason);
    }
}
